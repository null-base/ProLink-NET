using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using ProLink_NET.Models;
using ProLink_NET.Util;

namespace ProLink_NET.Network;

/// <summary>
/// Pro DJ Link ネットワーク上の仮想CDJとして動作するクラス。
/// beat-link の VirtualCdj.java に対応。
/// 
/// 機能:
/// - Keep-Alive パケットの定期送信 (ポート50000)
/// - ステータスパケットの受信 (ポート50002)
/// - ネットワークインターフェースの自動検出
/// - デバイス番号の自動取得
/// </summary>
public class VirtualCdj : IDisposable
{
    /// <summary>アナウンス・Keep-Alive パケット送信先ポート</summary>
    public const int AnnouncePort = 50000;

    /// <summary>ステータスパケット受信ポート</summary>
    public const int StatusPort = 50002;

    /// <summary>Keep-Alive パケットの送信間隔</summary>
    public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromMilliseconds(1500);

    private UdpClient? _announceSender;
    private UdpClient? _statusReceiver;
    private CancellationTokenSource? _cts;
    private Task? _keepAliveTask;
    private Task? _statusListenTask;
    private bool _disposed;

    /// <summary>デバイス名</summary>
    public string DeviceName { get; }

    /// <summary>デバイス番号 (1-6, or 127)</summary>
    public byte DeviceNumber { get; private set; }

    /// <summary>使用するネットワークインターフェースのIPアドレス</summary>
    public IPAddress? LocalAddress { get; private set; }

    /// <summary>MACアドレス</summary>
    public byte[] MacAddress { get; private set; } = new byte[6];

    /// <summary>実行中か否か</summary>
    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

    #region Events

    /// <summary>CDJのステータスパケットを受信した時に発火する。</summary>
    public event EventHandler<CdjStatus>? CdjStatusReceived;

    /// <summary>ミキサーのステータスパケットを受信した時に発火する。</summary>
    public event EventHandler<MixerStatus>? MixerStatusReceived;

    /// <summary>任意のデバイスステータスパケットを受信した時に発火する。</summary>
    public event EventHandler<DeviceUpdate>? StatusReceived;

    /// <summary>エラー時に発火する。</summary>
    public event EventHandler<Exception>? Error;

    #endregion

    /// <summary>
    /// VirtualCdj を作成する。
    /// </summary>
    /// <param name="deviceName">ネットワーク上で表示されるデバイス名 (最大20文字)</param>
    /// <param name="deviceNumber">デバイス番号 (0 = 自動取得)</param>
    public VirtualCdj(string deviceName = "ProLink-NET", byte deviceNumber = 0)
    {
        DeviceName = deviceName.Length > 20 ? deviceName[..20] : deviceName;
        DeviceNumber = deviceNumber;
    }

    /// <summary>
    /// VirtualCdj を開始する。
    /// DeviceFinder を渡すと、未使用のデバイス番号を自動取得し、ネットワークインターフェースを自動検出する。
    /// </summary>
    public Task StartAsync(DeviceFinder? deviceFinder = null, CancellationToken externalToken = default)
    {
        if (IsRunning)
            throw new InvalidOperationException("VirtualCdj is already running.");

        _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);

        // ネットワークインターフェースの自動検出
        DetectNetworkInterface(deviceFinder);

        // デバイス番号の自動取得
        if (DeviceNumber == 0 && deviceFinder != null)
        {
            DeviceNumber = deviceFinder.FindUnusedDeviceNumber(5);
        }
        else if (DeviceNumber == 0)
        {
            DeviceNumber = 5; // デフォルト
        }

        // Keep-Alive 送信用 UdpClient
        _announceSender = new UdpClient();
        _announceSender.EnableBroadcast = true;

        // ステータス受信用 UdpClient
        _statusReceiver = new UdpClient();
        _statusReceiver.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _statusReceiver.Client.Bind(new IPEndPoint(IPAddress.Any, StatusPort));

        var token = _cts.Token;

        _keepAliveTask = Task.Run(() => KeepAliveLoopAsync(token), token);
        _statusListenTask = Task.Run(() => StatusListenLoopAsync(token), token);

        return Task.CompletedTask;
    }

    /// <summary>
    /// 停止する。
    /// </summary>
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

    #region Keep-Alive

    private async Task KeepAliveLoopAsync(CancellationToken ct)
    {
        var endpoint = new IPEndPoint(IPAddress.Broadcast, AnnouncePort);

        // 初回アナウンスパケットを3回送信 (beat-link 準拠)
        var initialPacket = BuildInitialAnnouncementPacket();
        for (int i = 0; i < 3 && !ct.IsCancellationRequested; i++)
        {
            await _announceSender!.SendAsync(initialPacket, initialPacket.Length, endpoint);
            await Task.Delay(300, ct);
        }

        // Keep-Alive パケットの定期送信
        var keepAlivePacket = BuildKeepAlivePacket();
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await _announceSender!.SendAsync(keepAlivePacket, keepAlivePacket.Length, endpoint);
                await Task.Delay(KeepAliveInterval, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// 初回アナウンスパケット (type 0x06) を構築する。
    /// beat-link DeviceFinder / VirtualCdj の起動シーケンスに準拠。
    /// </summary>
    private byte[] BuildInitialAnnouncementPacket()
    {
        var packet = new byte[0x26];
        PacketUtil.WriteHeader(packet);
        packet[0x0A] = 0x06; // パケットタイプ: 初回アナウンス
        packet[0x0B] = 0x01; // サブタイプ

        // デバイス名 (0x0C から 20バイト)
        PacketUtil.WriteDeviceName(packet, 0x0C, DeviceName);

        // 構造体長
        packet[0x20] = 0x01;
        packet[0x21] = DeviceNumber;
        packet[0x24] = (byte)DeviceType.Cdj; // CDJ として振る舞う
        // MAC アドレス不要 (初回パケット)

        return packet;
    }

    /// <summary>
    /// Keep-Alive パケット (type 0x0A) を構築する。
    /// beat-link VirtualCdj.java の sendAnnouncement() に準拠。
    /// </summary>
    private byte[] BuildKeepAlivePacket()
    {
        var packet = new byte[0x36];
        PacketUtil.WriteHeader(packet);
        packet[0x0A] = 0x0A; // パケットタイプ: Keep-Alive
        packet[0x0B] = 0x01; // サブタイプ

        // デバイス名 (0x0C から 20バイト)
        PacketUtil.WriteDeviceName(packet, 0x0C, DeviceName);

        // 構造体長
        packet[0x1F] = 0x11; // 後続データ長
        packet[0x20] = 0x01;

        // デバイス番号
        packet[0x21] = DeviceNumber;

        // デバイスタイプ
        packet[0x24] = (byte)DeviceType.Cdj;

        // MACアドレス (0x26-0x2B)
        if (MacAddress.Length == 6)
        {
            Buffer.BlockCopy(MacAddress, 0, packet, 0x26, 6);
        }

        // IPアドレス (0x2C-0x2F)
        if (LocalAddress != null && LocalAddress != IPAddress.None)
        {
            var ipBytes = LocalAddress.GetAddressBytes();
            Buffer.BlockCopy(ipBytes, 0, packet, 0x2C, 4);
        }

        // 追加フィールド
        packet[0x30] = 0x01; // デバイス数
        packet[0x34] = DeviceNumber;

        return packet;
    }

    #endregion

    #region Status Listener

    private async Task StatusListenLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = await _statusReceiver!.ReceiveAsync(ct);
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
                case 0x0A: // CDJ Status
                    var cdjStatus = CdjStatus.Parse(data, remoteEndPoint.Address);
                    if (cdjStatus != null)
                    {
                        CdjStatusReceived?.Invoke(this, cdjStatus);
                        StatusReceived?.Invoke(this, cdjStatus);
                    }
                    break;

                case 0x29: // Mixer Status
                    var mixerStatus = MixerStatus.Parse(data, remoteEndPoint.Address);
                    if (mixerStatus != null)
                    {
                        MixerStatusReceived?.Invoke(this, mixerStatus);
                        StatusReceived?.Invoke(this, mixerStatus);
                    }
                    break;

                // 他のパケットタイプは今後追加可能
            }
        }
        catch (Exception ex)
        {
            Error?.Invoke(this, ex);
        }
    }

    #endregion

    #region Network Interface Detection

    /// <summary>
    /// ネットワークインターフェースを自動検出する。
    /// DeviceFinder が動作している場合、発見済みデバイスと同じサブネットのインターフェースを優先する。
    /// </summary>
    private void DetectNetworkInterface(DeviceFinder? deviceFinder)
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces()
            .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                         ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .ToList();

        // 発見済みデバイスがある場合、同じサブネットのインターフェースを検索
        if (deviceFinder != null)
        {
            foreach (var device in deviceFinder.CurrentDevices)
            {
                if (device.IpAddress == null || device.IpAddress.Equals(IPAddress.None))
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

        // デバイスが見つからない場合、最初の適切なインターフェースを使用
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

        // フォールバック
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

    #endregion

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopAsync().GetAwaiter().GetResult();
        GC.SuppressFinalize(this);
    }
}

