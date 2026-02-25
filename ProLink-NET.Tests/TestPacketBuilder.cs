using System;
using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Tests
{
    /// <summary>
    /// テスト用のパケットビルダーヘルパー。
    /// 各テストで使用する Pro DJ Link パケットを構築する。
    /// </summary>
    internal static class TestPacketBuilder
    {
        /// <summary>ヘッダ付きの空パケットを生成する。</summary>
        public static byte[] CreatePacketWithHeader(int size, byte packetType = 0x0A)
        {
            var data = new byte[size];
            PacketUtil.WriteHeader(data);
            data[0x0A] = packetType;
            return data;
        }

        /// <summary>Keep-Alive パケット (type 0x0A) を構築する。</summary>
        public static byte[] CreateKeepAlivePacket(string deviceName, byte deviceNumber, byte deviceType = 0x01,
            byte[] mac = null, IPAddress ip = null)
        {
            var data = new byte[0x36];
            PacketUtil.WriteHeader(data);
            data[0x0A] = 0x0A; // keep-alive
            data[0x0B] = 0x01;
            PacketUtil.WriteDeviceName(data, 0x0C, deviceName);
            data[0x21] = deviceNumber;
            data[0x24] = deviceType;

            if (mac == null) mac = new byte[] { 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF };
            Buffer.BlockCopy(mac, 0, data, 0x26, 6);

            if (ip == null) ip = IPAddress.Parse("192.168.1.10");
            Buffer.BlockCopy(ip.GetAddressBytes(), 0, data, 0x2C, 4);

            return data;
        }

        /// <summary>初回アナウンスパケット (type 0x06) を構築する。</summary>
        public static byte[] CreateInitialAnnouncementPacket(string deviceName, byte deviceNumber, byte deviceType = 0x01)
        {
            var data = new byte[0x26];
            PacketUtil.WriteHeader(data);
            data[0x0A] = 0x06;
            data[0x0B] = 0x01;
            PacketUtil.WriteDeviceName(data, 0x0C, deviceName);
            data[0x21] = deviceNumber;
            data[0x24] = deviceType;
            return data;
        }

        /// <summary>ビートパケット (type 0x28) を構築する。</summary>
        public static byte[] CreateBeatPacket(string deviceName, byte deviceNumber, ushort bpm100, uint pitch,
            byte beatWithinBar = 1, bool isMaster = false)
        {
            var data = new byte[0xA0]; // ビートパケットの通常サイズ
            PacketUtil.WriteHeader(data);
            data[0x0A] = 0x28;
            PacketUtil.WriteDeviceName(data, 0x0B, deviceName);
            data[0x21] = deviceNumber;

            // BPM @ 0x5A
            PacketUtil.WriteUInt16BE(data, 0x5A, bpm100);

            // Pitch @ 0x54
            PacketUtil.WriteUInt32BE(data, 0x54, pitch);

            // Beat within bar @ 0x5C
            data[0x5C] = beatWithinBar;

            // Master flag @ 0x9F
            if (isMaster) data[0x9F] = 0x01;

            return data;
        }

        /// <summary>CDJ ステータスパケット (type 0x0A) を構築する。</summary>
        public static byte[] CreateCdjStatusPacket(string deviceName, byte deviceNumber, ushort bpm100, uint pitch,
            byte flagByte = 0x05, bool isMaster = false, bool isSynced = false,
            byte beatWithinBar = 1, ushort trackNumber = 1, uint rekordboxId = 100,
            byte trackSource = 0x03, byte trackType = 0x01)
        {
            var data = new byte[0xCC];
            PacketUtil.WriteHeader(data);
            data[0x0A] = 0x0A;
            PacketUtil.WriteDeviceName(data, 0x0C, deviceName);
            data[0x21] = deviceNumber;

            data[0x27] = trackSource;
            data[0x28] = trackType;
            PacketUtil.WriteUInt16BE(data, 0x32, trackNumber);
            PacketUtil.WriteUInt32BE(data, 0x2C, rekordboxId);

            data[0x6E] = 0x00; // P1
            data[0x7E] = 0x00; // P3
            data[0x89] = flagByte; // F
            data[0x8B] = isMaster ? (byte)0x01 : (byte)0x00;
            data[0x8E] = isSynced ? (byte)0x01 : (byte)0x00;

            PacketUtil.WriteUInt16BE(data, 0x92, bpm100);
            PacketUtil.WriteUInt32BE(data, 0x98, pitch);

            data[0xA0] = beatWithinBar;
            PacketUtil.WriteUInt16BE(data, 0xA4, 0); // beats until cue
            PacketUtil.WriteUInt32BE(data, 0xA6, 42); // beat number

            return data;
        }

        /// <summary>ミキサーステータスパケット (type 0x29) を構築する。</summary>
        public static byte[] CreateMixerStatusPacket(string deviceName, byte deviceNumber, ushort bpm100, uint pitch,
            bool isMaster = false)
        {
            var data = new byte[0x38];
            PacketUtil.WriteHeader(data);
            data[0x0A] = 0x29;
            PacketUtil.WriteDeviceName(data, 0x0C, deviceName);
            data[0x21] = deviceNumber;
            data[0x27] = isMaster ? (byte)0x01 : (byte)0x00;
            PacketUtil.WriteUInt16BE(data, 0x2E, bpm100);
            PacketUtil.WriteUInt32BE(data, 0x30, pitch);
            return data;
        }
    }
}
