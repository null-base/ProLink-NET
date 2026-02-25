using System.Buffers.Binary;

namespace ProLink_NET.DbServer;

/// <summary>
/// DB サーバープロトコルのメッセージ。
/// beat-link の Message.java に対応。
///
/// メッセージフォーマット:
///   4 bytes : マジックヘッダ (0x872349ae)
///   4 bytes : トランザクション ID
///   2 bytes : メッセージタイプ
///   1 byte  : 引数数
///   12 bytes: 各引数タグ (4bytes × 最大3, 使わない分は 0)
///   N bytes : 引数データ
/// </summary>
public class Message
{
    /// <summary>DB サーバープロトコルのマジックヘッダ</summary>
    public const uint MagicHeader = 0x872349AE;

    /// <summary>トランザクション ID</summary>
    public uint TransactionId { get; }

    /// <summary>メッセージタイプ</summary>
    public MessageType Type { get; }

    /// <summary>引数フィールドの配列</summary>
    public IReadOnlyList<Field> Arguments { get; }

    public Message(uint transactionId, MessageType type, params Field[] arguments)
    {
        TransactionId = transactionId;
        Type = type;
        Arguments = arguments;
    }

    public Message(uint transactionId, MessageType type, IReadOnlyList<Field> arguments)
    {
        TransactionId = transactionId;
        Type = type;
        Arguments = arguments;
    }

    /// <summary>指定型の引数を取得する。</summary>
    public NumberField? GetNumberArg(int index)
    {
        if (index < Arguments.Count && Arguments[index] is NumberField nf) return nf;
        return null;
    }

    /// <summary>指定型の引数を取得する。</summary>
    public StringField? GetStringArg(int index)
    {
        if (index < Arguments.Count && Arguments[index] is StringField sf) return sf;
        return null;
    }

    /// <summary>指定型の引数を取得する。</summary>
    public BinaryField? GetBinaryArg(int index)
    {
        if (index < Arguments.Count && Arguments[index] is BinaryField bf) return bf;
        return null;
    }

    /// <summary>メッセージをストリームに書き込む。</summary>
    public void WriteTo(Stream stream)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(header, MagicHeader);
        stream.Write(header);

        // トランザクション ID
        Span<byte> txBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(txBuf, TransactionId);
        stream.Write(txBuf);

        // メッセージタイプ
        Span<byte> typeBuf = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(typeBuf, (ushort)Type);
        stream.Write(typeBuf);

        // 引数数
        byte argCount = (byte)Math.Min(Arguments.Count, 12);
        stream.WriteByte(argCount);

        // 引数タグリスト (最大12引数分 = 48バイト, 各4バイト)
        // beat-link では固定12スロット
        Span<byte> tagBuf = stackalloc byte[4];
        for (int i = 0; i < 12; i++)
        {
            tagBuf.Clear();
            if (i < Arguments.Count)
            {
                tagBuf[0] = Arguments[i].Tag;
            }
            stream.Write(tagBuf);
        }

        // 引数データ
        foreach (var arg in Arguments)
        {
            arg.WriteTo(stream);
        }
    }

    /// <summary>ストリームからメッセージを読み取る。</summary>
    public static Message ReadFrom(Stream stream)
    {
        // マジックヘッダの検証
        Span<byte> headerBuf = stackalloc byte[4];
        Field.ReadExact(stream, headerBuf);
        uint magic = BinaryPrimitives.ReadUInt32BigEndian(headerBuf);
        if (magic != MagicHeader)
            throw new InvalidDataException($"Invalid magic header: 0x{magic:X8}, expected 0x{MagicHeader:X8}");

        // トランザクション ID
        Span<byte> txBuf = stackalloc byte[4];
        Field.ReadExact(stream, txBuf);
        uint transactionId = BinaryPrimitives.ReadUInt32BigEndian(txBuf);

        // メッセージタイプ
        Span<byte> typeBuf = stackalloc byte[2];
        Field.ReadExact(stream, typeBuf);
        ushort typeRaw = BinaryPrimitives.ReadUInt16BigEndian(typeBuf);
        var type = Enum.IsDefined(typeof(MessageType), typeRaw)
            ? (MessageType)typeRaw
            : MessageType.Unknown;

        // 引数数
        Span<byte> argCountBuf = stackalloc byte[1];
        Field.ReadExact(stream, argCountBuf);
        int argCount = argCountBuf[0];

        // 引数タグリスト (12 slots × 4 bytes = 48 bytes)
        byte[] tagList = new byte[48];
        Field.ReadExact(stream, tagList);

        // 引数データを読み取る
        var arguments = new Field[argCount];
        for (int i = 0; i < argCount; i++)
        {
            arguments[i] = Field.ReadFrom(stream);
        }

        return new Message(transactionId, type, arguments);
    }

    /// <summary>ストリームからメッセージを非同期に読み取る。</summary>
    public static async Task<Message> ReadFromAsync(Stream stream, CancellationToken ct = default)
    {
        // 同期バージョンを Task.Run で包む (NetworkStream は CancellationToken 対応版もある)
        return await Task.Run(() => ReadFrom(stream), ct);
    }

    /// <summary>メッセージをバイト配列にシリアライズする。</summary>
    public byte[] ToBytes()
    {
        using var ms = new MemoryStream();
        WriteTo(ms);
        return ms.ToArray();
    }

    /// <summary>バイト配列からメッセージをデシリアライズする。</summary>
    public static Message FromBytes(byte[] data)
    {
        using var ms = new MemoryStream(data);
        return ReadFrom(ms);
    }

    public override string ToString()
    {
        return $"Message[Tx:{TransactionId} Type:{Type} Args:{Arguments.Count}]";
    }
}

