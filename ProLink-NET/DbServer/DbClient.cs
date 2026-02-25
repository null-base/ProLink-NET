using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace ProLink_NET.DbServer;

/// <summary>
/// CDJ の DB サーバー (ポート12523) に接続する TCP クライアント。
/// beat-link の Client.java に対応。
/// </summary>
public class DbClient : IDisposable
{
    /// <summary>DB サーバーのデフォルトポート</summary>
    public const int DefaultPort = 12523;

    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private uint _transactionCounter;
    private readonly object _lock = new();
    private bool _disposed;

    /// <summary>接続先のデバイス番号</summary>
    public byte RemoteDeviceNumber { get; }

    /// <summary>自デバイス番号</summary>
    public byte LocalDeviceNumber { get; }

    /// <summary>接続先 IP</summary>
    public IPAddress RemoteAddress { get; }

    /// <summary>接続中か否か</summary>
    public bool IsConnected => _tcp?.Connected ?? false;

    public DbClient(IPAddress remoteAddress, byte remoteDeviceNumber, byte localDeviceNumber)
    {
        RemoteAddress = remoteAddress;
        RemoteDeviceNumber = remoteDeviceNumber;
        LocalDeviceNumber = localDeviceNumber;
    }

    /// <summary>
    /// DB サーバーに接続し、ハンドシェイクを行う。
    /// </summary>
    public async Task ConnectAsync(CancellationToken ct = default)
    {
        _tcp = new TcpClient();
        await _tcp.ConnectAsync(RemoteAddress, DefaultPort, ct);
        _stream = _tcp.GetStream();

        // ハンドシェイク: セットアップメッセージを送信
        var setupMsg = new Message(
            NextTransactionId(),
            MessageType.Setup,
            new NumberField(LocalDeviceNumber));

        await SendMessageAsync(setupMsg, ct);

        // セットアップ応答を受信
        var response = await ReceiveMessageAsync(ct);
        // 応答の検証は省略 (beat-link でも最小限)
    }

    /// <summary>次のトランザクション ID を取得する。</summary>
    public uint NextTransactionId()
    {
        lock (_lock)
        {
            return ++_transactionCounter;
        }
    }

    /// <summary>
    /// リクエストを送信し、レスポンスを受信する。
    /// </summary>
    public async Task<Message> SendRequestAsync(Message request, CancellationToken ct = default)
    {
        await SendMessageAsync(request, ct);
        return await ReceiveMessageAsync(ct);
    }

    /// <summary>メッセージを送信する。</summary>
    public async Task SendMessageAsync(Message message, CancellationToken ct = default)
    {
        if (_stream == null) throw new InvalidOperationException("Not connected.");
        byte[] data = message.ToBytes();
        await _stream.WriteAsync(data, ct);
        await _stream.FlushAsync(ct);
    }

    /// <summary>メッセージを受信する。</summary>
    public async Task<Message> ReceiveMessageAsync(CancellationToken ct = default)
    {
        if (_stream == null) throw new InvalidOperationException("Not connected.");
        return await Message.ReadFromAsync(_stream, ct);
    }

    /// <summary>
    /// メタデータ要求メッセージを構築する。
    /// </summary>
    public Message BuildMetadataRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
    {
        return new Message(
            NextTransactionId(),
            MessageType.MetadataRequest,
            new NumberField(sourcePlayer),
            new NumberField((uint)slot),
            new NumberField(rekordboxId));
    }

    /// <summary>
    /// アルバムアート要求メッセージを構築する。
    /// </summary>
    public Message BuildArtRequest(byte sourcePlayer, TrackSourceSlotId slot, uint artworkId)
    {
        return new Message(
            NextTransactionId(),
            MessageType.AlbumArtRequest,
            new NumberField(sourcePlayer),
            new NumberField((uint)slot),
            new NumberField(artworkId));
    }

    /// <summary>
    /// ビートグリッド要求メッセージを構築する。
    /// </summary>
    public Message BuildBeatGridRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
    {
        return new Message(
            NextTransactionId(),
            MessageType.BeatGridRequest,
            new NumberField(sourcePlayer),
            new NumberField((uint)slot),
            new NumberField(rekordboxId));
    }

    /// <summary>
    /// 波形プレビュー要求メッセージを構築する。
    /// </summary>
    public Message BuildWaveformPreviewRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
    {
        return new Message(
            NextTransactionId(),
            MessageType.WaveformPreviewRequest,
            new NumberField(sourcePlayer),
            new NumberField((uint)slot),
            new NumberField(rekordboxId));
    }

    /// <summary>
    /// 波形詳細要求メッセージを構築する。
    /// </summary>
    public Message BuildWaveformDetailRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
    {
        return new Message(
            NextTransactionId(),
            MessageType.WaveformDetailRequest,
            new NumberField(sourcePlayer),
            new NumberField((uint)slot),
            new NumberField(rekordboxId));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _stream?.Dispose();
        _tcp?.Dispose();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// トラックソーススロット識別子 (DB サーバープロトコル用)。
/// </summary>
public enum TrackSourceSlotId : uint
{
    Unknown = 0,
    CdSlot = 1,
    SdSlot = 2,
    UsbSlot = 3,
    Collection = 4,
}

