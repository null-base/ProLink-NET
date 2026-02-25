using System.Collections.Concurrent;
using System.Net;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.DbServer;

/// <summary>
/// 複数のデバイスへの DB サーバー接続を管理するクラス。
/// beat-link の ConnectionManager.java に対応。
/// DeviceFinder のイベントを購読して接続を自動確立/切断する。
/// </summary>
public class ConnectionManager : IDisposable
{
    private readonly ConcurrentDictionary<byte, DbClient> _clients = new();
    private readonly DeviceFinder _deviceFinder;
    private readonly byte _localDeviceNumber;
    private bool _autoConnect;
    private bool _disposed;

    /// <summary>接続確立時に発火する。</summary>
    public event EventHandler<DbClient>? ClientConnected;

    /// <summary>接続切断時に発火する。</summary>
    public event EventHandler<byte>? ClientDisconnected;

    /// <summary>接続エラー時に発火する。</summary>
    public event EventHandler<(byte DeviceNumber, Exception Error)>? ConnectionError;

    /// <summary>
    /// ConnectionManager を作成する。
    /// </summary>
    /// <param name="deviceFinder">デバイス発見サービス</param>
    /// <param name="localDeviceNumber">自分のデバイス番号 (VirtualCdj から取得)</param>
    public ConnectionManager(DeviceFinder deviceFinder, byte localDeviceNumber)
    {
        _deviceFinder = deviceFinder ?? throw new ArgumentNullException(nameof(deviceFinder));
        _localDeviceNumber = localDeviceNumber;
    }

    /// <summary>
    /// 自動接続を開始する。
    /// 既に発見されているデバイスと新規デバイスに自動接続する。
    /// </summary>
    public async Task StartAutoConnectAsync(CancellationToken ct = default)
    {
        _autoConnect = true;
        _deviceFinder.DeviceFound += OnDeviceFound;
        _deviceFinder.DeviceLost += OnDeviceLost;

        // 既存デバイスに接続
        foreach (var device in _deviceFinder.CurrentDevices)
        {
            await TryConnectAsync(device, ct);
        }
    }

    /// <summary>
    /// 自動接続を停止し、全接続を閉じる。
    /// </summary>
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

    /// <summary>
    /// 指定デバイスへの接続を取得する。
    /// </summary>
    public DbClient? GetClient(byte deviceNumber)
    {
        _clients.TryGetValue(deviceNumber, out var client);
        return client;
    }

    /// <summary>
    /// 手動で特定のデバイスに接続する。
    /// </summary>
    public async Task<DbClient?> ConnectAsync(IPAddress address, byte deviceNumber, CancellationToken ct = default)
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
            ConnectionError?.Invoke(this, (deviceNumber, ex));
            return null;
        }
    }

    /// <summary>
    /// 指定デバイスの接続を切断する。
    /// </summary>
    public void Disconnect(byte deviceNumber)
    {
        if (_clients.TryRemove(deviceNumber, out var client))
        {
            client.Dispose();
            ClientDisconnected?.Invoke(this, deviceNumber);
        }
    }

    private async void OnDeviceFound(object? sender, DeviceAnnouncement device)
    {
        if (_autoConnect)
        {
            await TryConnectAsync(device);
        }
    }

    private void OnDeviceLost(object? sender, DeviceAnnouncement device)
    {
        Disconnect(device.DeviceNumber);
    }

    private async Task TryConnectAsync(DeviceAnnouncement device, CancellationToken ct = default)
    {
        // 自分自身には接続しない
        if (device.DeviceNumber == _localDeviceNumber) return;
        if (device.IpAddress == null || device.IpAddress.Equals(IPAddress.None)) return;

        try
        {
            await ConnectAsync(device.IpAddress, device.DeviceNumber, ct);
        }
        catch (Exception ex)
        {
            ConnectionError?.Invoke(this, (device.DeviceNumber, ex));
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

