using System.Buffers.Binary;

namespace ProLink_NET.DbServer;

/// <summary>
/// バイナリデータフィールド。
/// beat-link の BinaryField.java に対応。
/// タグ 0x14 + 4バイト長 + raw bytes。
/// </summary>
public sealed class BinaryField : Field
{
    public override byte Tag => Tags.Binary;

    /// <summary>バイナリデータ</summary>
    public byte[] Value { get; }

    public BinaryField(byte[] value)
    {
        Value = value ?? Array.Empty<byte>();
    }

    public override void WriteTo(Stream stream)
    {
        WriteTag(stream);
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)Value.Length);
        stream.Write(lenBuf);
        stream.Write(Value);
    }

    public override int GetSize() => 4 + 4 + Value.Length; // tag + length + payload

    internal static BinaryField ReadPayload(Stream stream)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        ReadExact(stream, lenBuf);
        uint length = BinaryPrimitives.ReadUInt32BigEndian(lenBuf);

        byte[] data = new byte[length];
        if (length > 0)
            ReadExact(stream, data);

        return new BinaryField(data);
    }

    public override string ToString() => $"BinaryField({Value.Length} bytes)";

    public override bool Equals(object? obj) => obj is BinaryField other && Value.AsSpan().SequenceEqual(other.Value);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (byte b in Value) hash.Add(b);
        return hash.ToHashCode();
    }
}

