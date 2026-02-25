using System;
using System.Linq;
using System.Net;
using System.Text;

namespace ProLink_NET.Util
{
    /// <summary>
    /// Pro DJ Link パケットの解析・構築に使うユーティリティメソッド群。
    /// beat-link の Util.java に対応。
    /// </summary>
    public static class PacketUtil
    {
        /// <summary>
        /// Pro DJ Link パケットの共通マジックヘッダ (10 bytes)。
        /// </summary>
        public static readonly byte[] ProLinkHeader = { 0x51, 0x73, 0x70, 0x74, 0x31, 0x57, 0x6D, 0x4A, 0x4F, 0x4C };

        /// <summary>
        /// パケットが Pro DJ Link プロトコルのヘッダで始まるかを検証する。
        /// </summary>
        public static bool ValidateHeader(byte[] data)
        {
            if (data == null || data.Length < ProLinkHeader.Length)
                return false;

            for (int i = 0; i < ProLinkHeader.Length; i++)
            {
                if (data[i] != ProLinkHeader[i])
                    return false;
            }
            return true;
        }

        /// <summary>
        /// パケットのタイプバイト (オフセット 0x0A) を取得する。
        /// </summary>
        public static byte GetPacketType(byte[] data)
        {
            if (data == null || data.Length <= 0x0A)
                return 0;
            return data[0x0A];
        }

        /// <summary>
        /// パケットからデバイス名を読み取る。
        /// </summary>
        public static string ReadDeviceName(byte[] data, int offset, int maxLength = 20)
        {
            if (data == null) return string.Empty;
            if (data.Length < offset + maxLength)
                maxLength = data.Length - offset;
            if (maxLength <= 0) return string.Empty;

            int nullIndex = -1;
            for (int i = 0; i < maxLength; i++)
            {
                if (data[offset + i] == 0)
                {
                    nullIndex = i;
                    break;
                }
            }

            int length = nullIndex >= 0 ? nullIndex : maxLength;
            return Encoding.ASCII.GetString(data, offset, length);
        }

        /// <summary>
        /// BigEndian の 2 バイト符号なし整数を読み取る。
        /// </summary>
        public static ushort ReadUInt16BE(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        /// <summary>
        /// BigEndian の 4 バイト符号なし整数を読み取る。
        /// </summary>
        public static uint ReadUInt32BE(byte[] data, int offset)
        {
            return (uint)((data[offset] << 24) | (data[offset + 1] << 16) |
                          (data[offset + 2] << 8) | data[offset + 3]);
        }

        /// <summary>
        /// BigEndian の 4 バイト符号付き整数を読み取る。
        /// </summary>
        public static int ReadInt32BE(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) |
                   (data[offset + 2] << 8) | data[offset + 3];
        }

        /// <summary>
        /// ピッチ値(32bit)を実際のパーセンテージに変換する。
        /// </summary>
        public static double PitchToMultiplier(uint rawPitch)
        {
            return rawPitch / (double)0x100000;
        }

        /// <summary>
        /// ピッチ値を ±% 表示用に変換。
        /// </summary>
        public static double PitchToPercentage(uint rawPitch)
        {
            return (PitchToMultiplier(rawPitch) - 1.0) * 100.0;
        }

        /// <summary>
        /// BPM値(生の整数)を実際のBPMに変換する。
        /// </summary>
        public static double RawBpmToDouble(ushort rawBpm)
        {
            return rawBpm / 100.0;
        }

        /// <summary>
        /// IPアドレスを読み取る。
        /// </summary>
        public static IPAddress ReadIPAddress(byte[] data, int offset)
        {
            if (data == null || data.Length < offset + 4)
                return IPAddress.None;
            var bytes = new byte[4];
            Array.Copy(data, offset, bytes, 0, 4);
            return new IPAddress(bytes);
        }

        /// <summary>
        /// MACアドレスを6バイトから読み取る。
        /// </summary>
        public static byte[] ReadMacAddress(byte[] data, int offset)
        {
            if (data == null || data.Length < offset + 6)
                return new byte[6];
            var mac = new byte[6];
            Array.Copy(data, offset, mac, 0, 6);
            return mac;
        }

        /// <summary>
        /// MACアドレスを文字列表現に変換する。
        /// </summary>
        public static string FormatMacAddress(byte[] mac)
        {
            if (mac == null || mac.Length != 6)
                return "??:??:??:??:??:??";
            return string.Join(":", mac.Select(b => b.ToString("X2")));
        }

        /// <summary>
        /// BigEndian で 2 バイト値を書き込む。
        /// </summary>
        public static void WriteUInt16BE(byte[] data, int offset, ushort value)
        {
            data[offset] = (byte)(value >> 8);
            data[offset + 1] = (byte)(value & 0xFF);
        }

        /// <summary>
        /// BigEndian で 4 バイト値を書き込む。
        /// </summary>
        public static void WriteUInt32BE(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)(value >> 24);
            data[offset + 1] = (byte)((value >> 16) & 0xFF);
            data[offset + 2] = (byte)((value >> 8) & 0xFF);
            data[offset + 3] = (byte)(value & 0xFF);
        }

        /// <summary>
        /// パケットヘッダを書き込む (先頭11バイト)。
        /// </summary>
        public static void WriteHeader(byte[] data)
        {
            Array.Copy(ProLinkHeader, 0, data, 0, ProLinkHeader.Length);
        }

        /// <summary>
        /// デバイス名を ASCII でパケットに書き込む。
        /// </summary>
        public static void WriteDeviceName(byte[] data, int offset, string name, int maxLength = 20)
        {
            var nameBytes = Encoding.ASCII.GetBytes(name);
            var len = Math.Min(nameBytes.Length, maxLength);
            Array.Copy(nameBytes, 0, data, offset, len);
        }
    }
}
