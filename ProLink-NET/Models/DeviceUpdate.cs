using System;
using System.Net;

namespace ProLink_NET.Models
{
    /// <summary>
    /// 全てのデバイスステータスパケットの基底クラス。
    /// beat-link の DeviceUpdate.java に対応。
    /// </summary>
    public abstract class DeviceUpdate
    {
        /// <summary>パケットの生データ</summary>
        public byte[] RawData { get; }

        /// <summary>デバイス名</summary>
        public string DeviceName { get; }

        /// <summary>デバイス番号 (1-6)</summary>
        public byte DeviceNumber { get; }

        /// <summary>送信元IPアドレス</summary>
        public IPAddress Address { get; }

        /// <summary>パケット受信時刻</summary>
        public DateTimeOffset Timestamp { get; }

        protected DeviceUpdate(byte[] rawData, string deviceName, byte deviceNumber, IPAddress address)
        {
            RawData = rawData;
            DeviceName = deviceName;
            DeviceNumber = deviceNumber;
            Address = address;
            Timestamp = DateTimeOffset.UtcNow;
        }

        public override string ToString()
        {
            return $"{GetType().Name}[{DeviceName} #{DeviceNumber} @ {Address}]";
        }
    }
}
