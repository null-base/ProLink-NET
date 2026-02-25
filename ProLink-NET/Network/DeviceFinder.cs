using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Models;

namespace ProLink_NET.Network
{
    /// <summary>
    /// Pro DJ Link ネットワーク上のデバイスを発見・追跡するクラス。
    /// </summary>
    public class DeviceFinder : IDisposable
    {
        public const int AnnouncePort = 50000;
        public TimeSpan DeviceTimeout { get; set; } = TimeSpan.FromSeconds(5);
        public TimeSpan ExpirationCheckInterval { get; set; } = TimeSpan.FromSeconds(1);

        private UdpClient _udpClient;
        private CancellationTokenSource _cts;
        private Task _listenTask;
        private Task _expirationTask;
        private bool _disposed;

        private readonly ConcurrentDictionary<byte, DeviceAnnouncement> _devices = new ConcurrentDictionary<byte, DeviceAnnouncement>();

        public event EventHandler<DeviceAnnouncement> DeviceFound;
        public event EventHandler<DeviceAnnouncement> DeviceUpdated;
        public event EventHandler<DeviceAnnouncement> DeviceLost;
        public event EventHandler<DeviceAnnouncement> AnnouncementReceived;

        public IReadOnlyCollection<DeviceAnnouncement> CurrentDevices => _devices.Values.ToList().AsReadOnly();
        public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

        public Task StartAsync(CancellationToken externalToken = default)
        {
            if (IsRunning)
                throw new InvalidOperationException("DeviceFinder is already running.");

            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);

            _udpClient = new UdpClient();
            _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, AnnouncePort));
            _udpClient.EnableBroadcast = true;

            var token = _cts.Token;
            _listenTask = Task.Run(() => ListenLoopAsync(token), token);
            _expirationTask = Task.Run(() => ExpirationLoopAsync(token), token);

            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            if (_cts == null) return;
            _cts.Cancel();

            try { if (_listenTask != null) await _listenTask; }
            catch (OperationCanceledException) { }

            try { if (_expirationTask != null) await _expirationTask; }
            catch (OperationCanceledException) { }

            _udpClient?.Close();
            _udpClient?.Dispose();
            _udpClient = null;
            _cts.Dispose();
            _cts = null;

            foreach (var device in _devices.Values)
            {
                DeviceLost?.Invoke(this, device);
            }
            _devices.Clear();
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var result = await _udpClient.ReceiveAsync();
                    if (ct.IsCancellationRequested) break;
                    ProcessPacket(result.Buffer, result.RemoteEndPoint);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        internal void ProcessPacket(byte[] data, IPEndPoint remoteEndPoint)
        {
            var announcement = DeviceAnnouncement.Parse(data, remoteEndPoint.Address);
            if (announcement == null) return;

            AnnouncementReceived?.Invoke(this, announcement);

            byte deviceNum = announcement.DeviceNumber;
            if (deviceNum == 0) return;

            if (_devices.TryGetValue(deviceNum, out var existing))
            {
                _devices[deviceNum] = announcement;
                DeviceUpdated?.Invoke(this, announcement);
            }
            else
            {
                _devices[deviceNum] = announcement;
                DeviceFound?.Invoke(this, announcement);
            }
        }

        private async Task ExpirationLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(ExpirationCheckInterval, ct);
                    var now = DateTimeOffset.UtcNow;
                    foreach (var kvp in _devices)
                    {
                        if (now - kvp.Value.Timestamp > DeviceTimeout)
                        {
                            if (_devices.TryRemove(kvp.Key, out var removed))
                            {
                                DeviceLost?.Invoke(this, removed);
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
        }

        public DeviceAnnouncement GetDevice(byte deviceNumber)
        {
            _devices.TryGetValue(deviceNumber, out var device);
            return device;
        }

        public byte FindUnusedDeviceNumber(byte preferredNumber = 5)
        {
            if (!_devices.ContainsKey(preferredNumber))
                return preferredNumber;

            for (byte i = 1; i <= 6; i++)
            {
                if (!_devices.ContainsKey(i))
                    return i;
            }

            return 127;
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

