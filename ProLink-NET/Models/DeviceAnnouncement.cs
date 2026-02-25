using System;
using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models
{
    /// <summary>
    /// デバイスの発見・Keep-Aliveアナウンスメントパケットを表すクラス。
    /// beat-link の DeviceAnnouncement.java に対応。
    /// </summary>
    public class DeviceAnnouncement
    {
        public byte PacketType { get; set; }
        public string DeviceName { get; set; } = "";
        public byte DeviceNumber { get; set; }
        public DeviceType DeviceType { get; set; }
        public byte[] MacAddress { get; set; } = new byte[6];
        public IPAddress IpAddress { get; set; } = IPAddress.None;
        public DateTimeOffset Timestamp { get; set; }
        public byte[] RawData { get; set; } = Array.Empty<byte>();

        public bool IsKeepAlive => PacketType == 0x0A;
        public bool IsInitialAnnouncement => PacketType == 0x06;
        public const int MinKeepAliveSize = 0x36;
        public const int MinInitialAnnouncementSize = 0x25;

        public static DeviceAnnouncement Parse(byte[] data, IPAddress sourceAddress = null)
        {
            if (data == null || data.Length < MinInitialAnnouncementSize)
                return null;
            if (!PacketUtil.ValidateHeader(data))
                return null;

            byte packetType = data[0x0A];
            if (packetType != 0x06 && packetType != 0x0A)
                return null;

            string deviceName = PacketUtil.ReadDeviceName(data, 0x0C, 20);
            byte deviceNumber = data.Length > 0x21 ? data[0x21] : (byte)0;

            DeviceType deviceType = DeviceType.Unknown;
            if (data.Length > 0x24)
            {
                if (Enum.IsDefined(typeof(DeviceType), data[0x24]))
                    deviceType = (DeviceType)data[0x24];
            }

            byte[] mac = new byte[6];
            IPAddress ip = sourceAddress ?? IPAddress.None;

            if (packetType == 0x0A && data.Length >= MinKeepAliveSize)
            {
                mac = PacketUtil.ReadMacAddress(data, 0x26);
                ip = PacketUtil.ReadIPAddress(data, 0x2C);
            }

            return new DeviceAnnouncement
            {
                PacketType = packetType,
                DeviceName = deviceName,
                DeviceNumber = deviceNumber,
                DeviceType = deviceType,
                MacAddress = mac,
                IpAddress = ip,
                Timestamp = DateTimeOffset.UtcNow,
                RawData = data,
            };
        }

        public string MacAddressString => PacketUtil.FormatMacAddress(MacAddress);

        public override string ToString()
        {
            return $"DeviceAnnouncement[{DeviceName} #{DeviceNumber} Type:{DeviceType} IP:{IpAddress} MAC:{MacAddressString}]";
        }

        public override bool Equals(object obj)
        {
            if (!(obj is DeviceAnnouncement other)) return false;
            return DeviceNumber == other.DeviceNumber &&
                   DeviceName == other.DeviceName &&
                   IpAddress.Equals(other.IpAddress);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + DeviceNumber.GetHashCode();
                hash = hash * 31 + (DeviceName != null ? DeviceName.GetHashCode() : 0);
                hash = hash * 31 + (IpAddress != null ? IpAddress.GetHashCode() : 0);
                return hash;
            }
        }
    }
}
