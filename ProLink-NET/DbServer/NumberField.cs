using System;
using System.IO;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// 4バイト数値フィールド。
    /// </summary>
    public sealed class NumberField : Field
    {
        public override byte Tag => Tags.Number;
        public uint Value { get; }

        public NumberField(uint value) { Value = value; }
        public NumberField(int value) : this((uint)value) { }

        public override void WriteTo(Stream stream)
        {
            WriteTag(stream);
            byte[] buf = new byte[4];
            buf[0] = (byte)(Value >> 24);
            buf[1] = (byte)((Value >> 16) & 0xFF);
            buf[2] = (byte)((Value >> 8) & 0xFF);
            buf[3] = (byte)(Value & 0xFF);
            stream.Write(buf, 0, 4);
        }

        public override int GetSize() => 8;

        internal static NumberField ReadPayload(Stream stream)
        {
            byte[] buf = new byte[4];
            ReadExact(stream, buf, 0, 4);
            uint value = (uint)((buf[0] << 24) | (buf[1] << 16) | (buf[2] << 8) | buf[3]);
            return new NumberField(value);
        }

        public override string ToString() => $"NumberField({Value} / 0x{Value:X8})";
        public override bool Equals(object obj) => obj is NumberField other && Value == other.Value;
        public override int GetHashCode() => Value.GetHashCode();
    }
}
