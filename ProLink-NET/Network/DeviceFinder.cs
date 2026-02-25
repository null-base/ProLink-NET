using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using ProLink_NET.Models;

namespace ProLink_NET.Network;

/// <summary>
/// Pro DJ Link ネットワーク上のデバイスを発見・追跡するクラス。
/// beat-link の DeviceFinder.java に対応。
/// ポート50000のUDPブロードキャストをリッスンし、デバイスの出現・消失を通知する。
/// </summary>
public class DeviceFinder : IDisposable
{
    /// <summary>Pro DJ Link のアナウンスポート</summary>
    public const int AnnouncePort = 50000;

    /// <summary>デバイスが消失したと判定するまでのタイムアウト (秒)</summary>
    public TimeSpan DeviceTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>消失チェックの間隔</summary>
    public TimeSpan ExpirationCheckInterval { get; set; } = TimeSpan.FromSeconds(1);

    private UdpClient? _udpClient;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private Task? _expirationTask;
    private bool _disposed;

    /// <summary>発見済みデバイスの辞書 (DeviceNumber → DeviceAnnouncement)</summary>
    private readonly ConcurrentDictionary<byte, DeviceAnnouncement> _devices = new();

    #region Events

    /// <summary>新しいデバイスが発見された時に発火する。</summary>
    public event EventHandler<DeviceAnnouncement>? DeviceFound;

    /// <summary>既知のデバイスからの更新を受信した時に発火する。</summary>
    public event EventHandler<DeviceAnnouncement>? DeviceUpdated;

    /// <summary>デバイスが消失した (タイムアウト) 時に発火する。</summary>
    public event EventHandler<DeviceAnnouncement>? DeviceLost;

    /// <summary>アナウンスパケットを受信するたびに発火する (デバッグ用)。</summary>
    public event EventHandler<DeviceAnnouncement>? AnnouncementReceived;

    #endregion

    #region Properties

    /// <summary>現在発見済みのデバイス一覧。</summary>
    public IReadOnlyCollection<DeviceAnnouncement> CurrentDevices => _devices.Values.ToList().AsReadOnly();

    /// <summary>リスニング中か否か。</summary>
    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

    #endregion

    /// <summary>
    /// デバイス発見リスナーを開始する。
    /// </summary>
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

    /// <summary>
    /// リスニングを停止する。
    /// </summary>
    public async Task StopAsync()
    {
        if (_cts == null) return;

        _cts.Cancel();

        try
        {
            if (_listenTask != null) await _listenTask;
        }
        catch (OperationCanceledException) { }

        try
        {
            if (_expirationTask != null) await _expirationTask;
        }
        catch (OperationCanceledException) { }

        _udpClient?.Close();
        _udpClient?.Dispose();
        _udpClient = null;
        _cts.Dispose();
        _cts = null;

        // デバイスリストをクリアし、消失通知を送信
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
                var result = await _udpClient!.ReceiveAsync(ct);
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
        if (deviceNum == 0) return; // デバイス番号0は無視

        if (_devices.TryGetValue(deviceNum, out var existing))
        {
            // 既知デバイスの更新
            _devices[deviceNum] = announcement;
            DeviceUpdated?.Invoke(this, announcement);
        }
        else
        {
            // 新規デバイスの発見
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

    /// <summary>
    /// 特定のデバイス番号のデバイスを取得する。
    /// </summary>
    public DeviceAnnouncement? GetDevice(byte deviceNumber)
    {
        _devices.TryGetValue(deviceNumber, out var device);
        return device;
    }

    /// <summary>
    /// 使用されていないデバイス番号を取得する (1-6の範囲)。
    /// VirtualCdj がクレームするために使用。
    /// </summary>
    public byte FindUnusedDeviceNumber(byte preferredNumber = 5)
    {
        if (!_devices.ContainsKey(preferredNumber))
            return preferredNumber;

        for (byte i = 1; i <= 6; i++)
        {
            if (!_devices.ContainsKey(i))
                return i;
        }

        // 空きが無い場合は 127 を使用 (beat-link の慣例)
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

