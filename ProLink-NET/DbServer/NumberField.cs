using System.Buffers.Binary;

namespace ProLink_NET.DbServer;

/// <summary>
/// 4バイト数値フィールド。
/// beat-link の NumberField.java に対応。
/// タグ 0x0f + 4バイト BigEndian 値。
/// </summary>
public sealed class NumberField : Field
{
    public override byte Tag => Tags.Number;

    /// <summary>数値 (符号なし32bit)</summary>
    public uint Value { get; }

    public NumberField(uint value)
    {
        Value = value;
    }

    public NumberField(int value) : this((uint)value) { }

    public override void WriteTo(Stream stream)
    {
        WriteTag(stream);
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf, Value);
        stream.Write(buf);
    }

    public override int GetSize() => 8; // 4 tag + 4 value

    internal static NumberField ReadPayload(Stream stream)
    {
        Span<byte> buf = stackalloc byte[4];
        ReadExact(stream, buf);
        uint value = BinaryPrimitives.ReadUInt32BigEndian(buf);
        return new NumberField(value);
    }

    public override string ToString() => $"NumberField({Value} / 0x{Value:X8})";

    public override bool Equals(object? obj) => obj is NumberField other && Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();
}

