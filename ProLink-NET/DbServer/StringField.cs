using System.Buffers.Binary;
using System.Text;

namespace ProLink_NET.DbServer;

/// <summary>
/// UTF-16BE 文字列フィールド。
/// beat-link の StringField.java に対応。
/// タグ 0x26 + 4バイト長 + UTF-16BE ペイロード。
/// </summary>
public sealed class StringField : Field
{
    public override byte Tag => Tags.String;

    /// <summary>文字列値</summary>
    public string Value { get; }

    public StringField(string value)
    {
        Value = value ?? string.Empty;
    }

    public override void WriteTo(Stream stream)
    {
        WriteTag(stream);
        // UTF-16BE エンコード (ヌル終端含む)
        byte[] encoded = Encoding.BigEndianUnicode.GetBytes(Value + "\0");
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)encoded.Length);
        stream.Write(lenBuf);
        stream.Write(encoded);
    }

    public override int GetSize()
    {
        int strBytes = Encoding.BigEndianUnicode.GetByteCount(Value + "\0");
        return 4 + 4 + strBytes; // tag + length + payload
    }

    internal static StringField ReadPayload(Stream stream)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        ReadExact(stream, lenBuf);
        uint length = BinaryPrimitives.ReadUInt32BigEndian(lenBuf);

        if (length == 0)
            return new StringField(string.Empty);

        byte[] data = new byte[length];
        ReadExact(stream, data);

        // UTF-16BE デコード、ヌル終端を除去
        string value = Encoding.BigEndianUnicode.GetString(data).TrimEnd('\0');
        return new StringField(value);
    }

    public override string ToString() => $"StringField(\"{Value}\")";

    public override bool Equals(object? obj) => obj is StringField other && Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();
}

