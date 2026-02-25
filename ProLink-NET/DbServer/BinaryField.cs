using System;
using System.IO;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// バイナリデータフィールド。
    /// </summary>
    public sealed class BinaryField : Field
    {
        public override byte Tag => Tags.Binary;
        public byte[] Value { get; }

        public BinaryField(byte[] value) { Value = value ?? Array.Empty<byte>(); }

        public override void WriteTo(Stream stream)
        {
            WriteTag(stream);
            byte[] lenBuf = new byte[4];
            uint len = (uint)Value.Length;
            lenBuf[0] = (byte)(len >> 24);
            lenBuf[1] = (byte)((len >> 16) & 0xFF);
            lenBuf[2] = (byte)((len >> 8) & 0xFF);
            lenBuf[3] = (byte)(len & 0xFF);
            stream.Write(lenBuf, 0, 4);
            if (Value.Length > 0)
                stream.Write(Value, 0, Value.Length);
        }

        public override int GetSize() => 4 + 4 + Value.Length;

        internal static BinaryField ReadPayload(Stream stream)
        {
            byte[] lenBuf = new byte[4];
            ReadExact(stream, lenBuf, 0, 4);
            uint length = (uint)((lenBuf[0] << 24) | (lenBuf[1] << 16) | (lenBuf[2] << 8) | lenBuf[3]);

            byte[] data = new byte[length];
            if (length > 0)
                ReadExact(stream, data, 0, (int)length);

            return new BinaryField(data);
        }

        public override string ToString() => $"BinaryField({Value.Length} bytes)";

        public override bool Equals(object obj)
        {
            if (!(obj is BinaryField other)) return false;
            if (Value.Length != other.Value.Length) return false;
            for (int i = 0; i < Value.Length; i++)
            {
                if (Value[i] != other.Value[i]) return false;
            }
            return true;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                foreach (byte b in Value)
                    hash = hash * 31 + b;
                return hash;
            }
        }
    }
}
