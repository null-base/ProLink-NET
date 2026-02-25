using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// 複数のデバイスへの DB サーバー接続を管理するクラス。
    /// </summary>
    public class ConnectionManager : IDisposable
    {
        private readonly ConcurrentDictionary<byte, DbClient> _clients = new ConcurrentDictionary<byte, DbClient>();
        private readonly DeviceFinder _deviceFinder;
        private readonly byte _localDeviceNumber;
        private bool _autoConnect;
        private bool _disposed;

        public event EventHandler<DbClient> ClientConnected;
        public event EventHandler<byte> ClientDisconnected;
        public event EventHandler<ConnectionErrorEventArgs> ConnectionError;

        public ConnectionManager(DeviceFinder deviceFinder, byte localDeviceNumber)
        {
            _deviceFinder = deviceFinder ?? throw new ArgumentNullException(nameof(deviceFinder));
            _localDeviceNumber = localDeviceNumber;
        }

        public async Task StartAutoConnectAsync(CancellationToken ct = default)
        {
            _autoConnect = true;
            _deviceFinder.DeviceFound += OnDeviceFound;
            _deviceFinder.DeviceLost += OnDeviceLost;

            foreach (var device in _deviceFinder.CurrentDevices)
            {
                await TryConnectAsync(device, ct);
            }
        }

        public void StopAutoConnect()
        {
            _autoConnect = false;
            _deviceFinder.DeviceFound -= OnDeviceFound;
            _deviceFinder.DeviceLost -= OnDeviceLost;

            foreach (var kvp in _clients)
            {
                kvp.Value.Dispose();
                ClientDisconnected?.Invoke(this, kvp.Key);
            }
            _clients.Clear();
        }

        public DbClient GetClient(byte deviceNumber)
        {
            _clients.TryGetValue(deviceNumber, out var client);
            return client;
        }

        public async Task<DbClient> ConnectAsync(IPAddress address, byte deviceNumber, CancellationToken ct = default)
        {
            if (_clients.ContainsKey(deviceNumber))
                return _clients[deviceNumber];

            var client = new DbClient(address, deviceNumber, _localDeviceNumber);
            try
            {
                await client.ConnectAsync(ct);
                _clients[deviceNumber] = client;
                ClientConnected?.Invoke(this, client);
                return client;
            }
            catch (Exception ex)
            {
                client.Dispose();
                ConnectionError?.Invoke(this, new ConnectionErrorEventArgs(deviceNumber, ex));
                return null;
            }
        }

        public void Disconnect(byte deviceNumber)
        {
            if (_clients.TryRemove(deviceNumber, out var client))
            {
                client.Dispose();
                ClientDisconnected?.Invoke(this, deviceNumber);
            }
        }

        private async void OnDeviceFound(object sender, DeviceAnnouncement device)
        {
            if (_autoConnect)
            {
                await TryConnectAsync(device);
            }
        }

        private void OnDeviceLost(object sender, DeviceAnnouncement device)
        {
            Disconnect(device.DeviceNumber);
        }

        private async Task TryConnectAsync(DeviceAnnouncement device, CancellationToken ct = default)
        {
            if (device.DeviceNumber == _localDeviceNumber) return;
            if (device.IpAddress == null || device.IpAddress.Equals(IPAddress.None)) return;

            try
            {
                await ConnectAsync(device.IpAddress, device.DeviceNumber, ct);
            }
            catch (Exception ex)
            {
                ConnectionError?.Invoke(this, new ConnectionErrorEventArgs(device.DeviceNumber, ex));
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopAutoConnect();
            GC.SuppressFinalize(this);
        }
    }

    public class ConnectionErrorEventArgs : EventArgs
    {
        public byte DeviceNumber { get; }
        public Exception Error { get; }
        public ConnectionErrorEventArgs(byte deviceNumber, Exception error)
        {
            DeviceNumber = deviceNumber;
            Error = error;
        }
    }
}
