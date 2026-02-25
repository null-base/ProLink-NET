using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// DB サーバープロトコルのフィールド基底クラス。
    /// beat-link の Field.java に対応。
    /// 各フィールドは 4バイトタグで始まり、タイプに応じたペイロードが続く。
    /// </summary>
    public abstract class Field
    {
        /// <summary>フィールドタグ定数</summary>
        public static class Tags
        {
            /// <summary>4バイト数値フィールド (0x0f)</summary>
            public const byte Number = 0x0f;

            /// <summary>UTF-16BE 文字列フィールド (0x26)</summary>
            public const byte String = 0x26;

            /// <summary>バイナリデータフィールド (0x14)</summary>
            public const byte Binary = 0x14;
        }

        /// <summary>フィールドタイプタグ</summary>
        public abstract byte Tag { get; }

        /// <summary>フィールドをストリームに書き込む。</summary>
        public abstract void WriteTo(Stream stream);

        /// <summary>フィールドのバイトサイズ（タグ含む）。</summary>
        public abstract int GetSize();

        /// <summary>
        /// ストリームからフィールドを1つ読み取る。
        /// タグバイトによりサブクラスのいずれかを返す。
        /// </summary>
        public static Field ReadFrom(Stream stream)
        {
            byte[] tagBuf = new byte[4];
            ReadExact(stream, tagBuf, 0, 4);
            byte tag = tagBuf[0];

            switch (tag)
            {
                case Tags.Number: return NumberField.ReadPayload(stream);
                case Tags.String: return StringField.ReadPayload(stream);
                case Tags.Binary: return BinaryField.ReadPayload(stream);
                default: throw new InvalidDataException($"Unknown field tag: 0x{tag:X2}");
            }
        }

        /// <summary>ストリームから正確にバッファサイズ分読み取る。</summary>
        internal static void ReadExact(Stream stream, byte[] buffer, int offset, int count)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int read = stream.Read(buffer, offset + totalRead, count - totalRead);
                if (read == 0) throw new EndOfStreamException("Unexpected end of stream while reading field.");
                totalRead += read;
            }
        }

        /// <summary>ストリームから正確にバッファサイズ分非同期読み取る。</summary>
        internal static async Task ReadExactAsync(Stream stream, byte[] buffer, int offset, int count, CancellationToken ct = default)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int read = await stream.ReadAsync(buffer, offset + totalRead, count - totalRead, ct);
                if (read == 0) throw new EndOfStreamException("Unexpected end of stream while reading field.");
                totalRead += read;
            }
        }

        /// <summary>4バイトタグを書き込む (tag, 0, 0, 0)。</summary>
        protected void WriteTag(Stream stream)
        {
            byte[] buf = new byte[4];
            buf[0] = Tag;
            stream.Write(buf, 0, 4);
        }
    }
}
