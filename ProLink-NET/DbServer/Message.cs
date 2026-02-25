using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// DB サーバープロトコルのメッセージ。
    /// </summary>
    public class Message
    {
        public const uint MagicHeader = 0x872349AE;

        public uint TransactionId { get; }
        public MessageType Type { get; }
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

        public NumberField GetNumberArg(int index)
        {
            if (index < Arguments.Count && Arguments[index] is NumberField nf) return nf;
            return null;
        }

        public StringField GetStringArg(int index)
        {
            if (index < Arguments.Count && Arguments[index] is StringField sf) return sf;
            return null;
        }

        public BinaryField GetBinaryArg(int index)
        {
            if (index < Arguments.Count && Arguments[index] is BinaryField bf) return bf;
            return null;
        }

        public void WriteTo(Stream stream)
        {
            byte[] header = new byte[4];
            WriteUInt32BE(header, 0, MagicHeader);
            stream.Write(header, 0, 4);

            byte[] txBuf = new byte[4];
            WriteUInt32BE(txBuf, 0, TransactionId);
            stream.Write(txBuf, 0, 4);

            byte[] typeBuf = new byte[2];
            WriteUInt16BE(typeBuf, 0, (ushort)Type);
            stream.Write(typeBuf, 0, 2);

            byte argCount = (byte)Math.Min(Arguments.Count, 12);
            stream.WriteByte(argCount);

            byte[] tagBuf = new byte[4];
            for (int i = 0; i < 12; i++)
            {
                tagBuf[0] = 0; tagBuf[1] = 0; tagBuf[2] = 0; tagBuf[3] = 0;
                if (i < Arguments.Count)
                {
                    tagBuf[0] = Arguments[i].Tag;
                }
                stream.Write(tagBuf, 0, 4);
            }

            foreach (var arg in Arguments)
            {
                arg.WriteTo(stream);
            }
        }

        public static Message ReadFrom(Stream stream)
        {
            byte[] headerBuf = new byte[4];
            Field.ReadExact(stream, headerBuf, 0, 4);
            uint magic = ReadUInt32BE(headerBuf, 0);
            if (magic != MagicHeader)
                throw new InvalidDataException($"Invalid magic header: 0x{magic:X8}, expected 0x{MagicHeader:X8}");

            byte[] txBuf = new byte[4];
            Field.ReadExact(stream, txBuf, 0, 4);
            uint transactionId = ReadUInt32BE(txBuf, 0);

            byte[] typeBuf = new byte[2];
            Field.ReadExact(stream, typeBuf, 0, 2);
            ushort typeRaw = ReadUInt16BE(typeBuf, 0);
            var type = Enum.IsDefined(typeof(MessageType), typeRaw)
                ? (MessageType)typeRaw
                : MessageType.Unknown;

            byte[] argCountBuf = new byte[1];
            Field.ReadExact(stream, argCountBuf, 0, 1);
            int argCount = argCountBuf[0];

            byte[] tagList = new byte[48];
            Field.ReadExact(stream, tagList, 0, 48);

            var arguments = new Field[argCount];
            for (int i = 0; i < argCount; i++)
            {
                arguments[i] = Field.ReadFrom(stream);
            }

            return new Message(transactionId, type, arguments);
        }

        public static async Task<Message> ReadFromAsync(Stream stream, CancellationToken ct = default)
        {
            return await Task.Run(() => ReadFrom(stream), ct);
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream())
            {
                WriteTo(ms);
                return ms.ToArray();
            }
        }

        public static Message FromBytes(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                return ReadFrom(ms);
            }
        }

        public override string ToString()
        {
            return $"Message[Tx:{TransactionId} Type:{Type} Args:{Arguments.Count}]";
        }

        private static void WriteUInt32BE(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)(value >> 24);
            buf[offset + 1] = (byte)((value >> 16) & 0xFF);
            buf[offset + 2] = (byte)((value >> 8) & 0xFF);
            buf[offset + 3] = (byte)(value & 0xFF);
        }

        private static void WriteUInt16BE(byte[] buf, int offset, ushort value)
        {
            buf[offset] = (byte)(value >> 8);
            buf[offset + 1] = (byte)(value & 0xFF);
        }

        private static uint ReadUInt32BE(byte[] buf, int offset)
        {
            return (uint)((buf[offset] << 24) | (buf[offset + 1] << 16) | (buf[offset + 2] << 8) | buf[offset + 3]);
        }

        private static ushort ReadUInt16BE(byte[] buf, int offset)
        {
            return (ushort)((buf[offset] << 8) | buf[offset + 1]);
        }
    }
}
