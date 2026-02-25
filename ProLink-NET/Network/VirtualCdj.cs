using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Models;
using ProLink_NET.Util;

namespace ProLink_NET.Network
{
    /// <summary>
    /// Pro DJ Link ネットワーク上の仮想CDJとして動作するクラス。
    /// </summary>
    public class VirtualCdj : IDisposable
    {
        public const int AnnouncePort = 50000;
        public const int StatusPort = 50002;
        public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromMilliseconds(1500);

        private UdpClient _announceSender;
        private UdpClient _statusReceiver;
        private CancellationTokenSource _cts;
        private Task _keepAliveTask;
        private Task _statusListenTask;
        private bool _disposed;

        public string DeviceName { get; }
        public byte DeviceNumber { get; private set; }
        public IPAddress LocalAddress { get; private set; }
        public byte[] MacAddress { get; private set; } = new byte[6];
        public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

        public event EventHandler<CdjStatus> CdjStatusReceived;
        public event EventHandler<MixerStatus> MixerStatusReceived;
        public event EventHandler<DeviceUpdate> StatusReceived;
        public event EventHandler<Exception> Error;

        public VirtualCdj(string deviceName = "ProLink-NET", byte deviceNumber = 0)
        {
            if (deviceName == null) deviceName = "ProLink-NET";
            DeviceName = deviceName.Length > 20 ? deviceName.Substring(0, 20) : deviceName;
            DeviceNumber = deviceNumber;
        }

        public Task StartAsync(DeviceFinder deviceFinder = null, CancellationToken externalToken = default)
        {
            if (IsRunning)
                throw new InvalidOperationException("VirtualCdj is already running.");

            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);

            DetectNetworkInterface(deviceFinder);

            if (DeviceNumber == 0 && deviceFinder != null)
            {
                DeviceNumber = deviceFinder.FindUnusedDeviceNumber();
            }
            else if (DeviceNumber == 0)
            {
                DeviceNumber = 5;
            }

            _announceSender = new UdpClient();
            _announceSender.EnableBroadcast = true;

            _statusReceiver = new UdpClient();
            _statusReceiver.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _statusReceiver.Client.Bind(new IPEndPoint(IPAddress.Any, StatusPort));

            var token = _cts.Token;
            _keepAliveTask = Task.Run(() => KeepAliveLoopAsync(token), token);
            _statusListenTask = Task.Run(() => StatusListenLoopAsync(token), token);

            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            if (_cts == null) return;
            _cts.Cancel();

            try { if (_keepAliveTask != null) await _keepAliveTask; }
            catch (OperationCanceledException) { }

            try { if (_statusListenTask != null) await _statusListenTask; }
            catch (OperationCanceledException) { }

            _announceSender?.Close();
            _announceSender?.Dispose();
            _announceSender = null;

            _statusReceiver?.Close();
            _statusReceiver?.Dispose();
            _statusReceiver = null;

            _cts.Dispose();
            _cts = null;
        }

        private async Task KeepAliveLoopAsync(CancellationToken ct)
        {
            var endpoint = new IPEndPoint(IPAddress.Broadcast, AnnouncePort);

            var initialPacket = BuildInitialAnnouncementPacket();
            for (int i = 0; i < 3 && !ct.IsCancellationRequested; i++)
            {
                await _announceSender.SendAsync(initialPacket, initialPacket.Length, endpoint);
                await Task.Delay(300, ct);
            }

            var keepAlivePacket = BuildKeepAlivePacket();
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await _announceSender.SendAsync(keepAlivePacket, keepAlivePacket.Length, endpoint);
                    await Task.Delay(KeepAliveInterval, ct);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        private byte[] BuildInitialAnnouncementPacket()
        {
            var packet = new byte[0x26];
            PacketUtil.WriteHeader(packet);
            packet[0x0A] = 0x06;
            packet[0x0B] = 0x01;
            PacketUtil.WriteDeviceName(packet, 0x0C, DeviceName);
            packet[0x20] = 0x01;
            packet[0x21] = DeviceNumber;
            packet[0x24] = (byte)DeviceType.Cdj;
            return packet;
        }

        private byte[] BuildKeepAlivePacket()
        {
            var packet = new byte[0x36];
            PacketUtil.WriteHeader(packet);
            packet[0x0A] = 0x0A;
            packet[0x0B] = 0x01;
            PacketUtil.WriteDeviceName(packet, 0x0C, DeviceName);
            packet[0x1F] = 0x11;
            packet[0x20] = 0x01;
            packet[0x21] = DeviceNumber;
            packet[0x24] = (byte)DeviceType.Cdj;

            if (MacAddress != null && MacAddress.Length == 6)
            {
                Buffer.BlockCopy(MacAddress, 0, packet, 0x26, 6);
            }

            if (LocalAddress != null && !LocalAddress.Equals(IPAddress.None))
            {
                var ipBytes = LocalAddress.GetAddressBytes();
                Buffer.BlockCopy(ipBytes, 0, packet, 0x2C, 4);
            }

            packet[0x30] = 0x01;
            packet[0x34] = DeviceNumber;
            return packet;
        }

        private async Task StatusListenLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var result = await _statusReceiver.ReceiveAsync();
                    if (ct.IsCancellationRequested) break;
                    ProcessStatusPacket(result.Buffer, result.RemoteEndPoint);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        private void ProcessStatusPacket(byte[] data, IPEndPoint remoteEndPoint)
        {
            try
            {
                if (!PacketUtil.ValidateHeader(data) || data.Length < 0x0B)
                    return;

                byte packetType = data[0x0A];

                switch (packetType)
                {
                    case 0x0A:
                        var cdjStatus = CdjStatus.Parse(data, remoteEndPoint.Address);
                        if (cdjStatus != null)
                        {
                            CdjStatusReceived?.Invoke(this, cdjStatus);
                            StatusReceived?.Invoke(this, cdjStatus);
                        }
                        break;

                    case 0x29:
                        var mixerStatus = MixerStatus.Parse(data, remoteEndPoint.Address);
                        if (mixerStatus != null)
                        {
                            MixerStatusReceived?.Invoke(this, mixerStatus);
                            StatusReceived?.Invoke(this, mixerStatus);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, ex);
            }
        }

        private void DetectNetworkInterface(DeviceFinder deviceFinder)
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                             ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .ToList();

            if (deviceFinder != null)
            {
                foreach (var device in deviceFinder.CurrentDevices)
                {
                    if (device.IpAddress.Equals(IPAddress.None))
                        continue;

                    foreach (var ni in interfaces)
                    {
                        var ipProps = ni.GetIPProperties();
                        foreach (var addr in ipProps.UnicastAddresses)
                        {
                            if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                                IsOnSameSubnet(addr.Address, device.IpAddress, addr.IPv4Mask))
                            {
                                LocalAddress = addr.Address;
                                MacAddress = ni.GetPhysicalAddress().GetAddressBytes();
                                if (MacAddress.Length != 6)
                                    MacAddress = new byte[6];
                                return;
                            }
                        }
                    }
                }
            }

            foreach (var ni in interfaces)
            {
                var ipProps = ni.GetIPProperties();
                foreach (var addr in ipProps.UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        LocalAddress = addr.Address;
                        MacAddress = ni.GetPhysicalAddress().GetAddressBytes();
                        if (MacAddress.Length != 6)
                            MacAddress = new byte[6];
                        return;
                    }
                }
            }

            LocalAddress = IPAddress.Loopback;
        }

        private static bool IsOnSameSubnet(IPAddress address1, IPAddress address2, IPAddress subnetMask)
        {
            var addr1Bytes = address1.GetAddressBytes();
            var addr2Bytes = address2.GetAddressBytes();
            var maskBytes = subnetMask.GetAddressBytes();

            if (addr1Bytes.Length != addr2Bytes.Length || addr1Bytes.Length != maskBytes.Length)
                return false;

            for (int i = 0; i < addr1Bytes.Length; i++)
            {
                if ((addr1Bytes[i] & maskBytes[i]) != (addr2Bytes[i] & maskBytes[i]))
                    return false;
            }
            return true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopAsync().GetAwaiter().GetResult();
            GC.SuppressFinalize(this);
        }
    }
}

