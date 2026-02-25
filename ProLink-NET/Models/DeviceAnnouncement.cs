using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models;

/// <summary>
/// デバイスの発見・Keep-Aliveアナウンスメントパケットを表すクラス。
/// beat-link の DeviceAnnouncement.java に対応。
/// ポート50000で受信するブロードキャストパケット。
/// </summary>
public class DeviceAnnouncement
{
    /// <summary>
    /// アナウンスパケットのタイプ。
    /// 0x06 = 初回アナウンス (起動時), 0x0A = keep-alive
    /// </summary>
    public byte PacketType { get; init; }

    /// <summary>デバイス名 (最大20文字)</summary>
    public string DeviceName { get; init; } = "";

    /// <summary>デバイス番号 (プレイヤー番号: 1-6)</summary>
    public byte DeviceNumber { get; init; }

    /// <summary>デバイスタイプ</summary>
    public DeviceType DeviceType { get; init; }

    /// <summary>MACアドレス (6バイト)</summary>
    public byte[] MacAddress { get; init; } = new byte[6];

    /// <summary>IPアドレス</summary>
    public IPAddress IpAddress { get; init; } = IPAddress.None;

    /// <summary>パケット受信時刻</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>パケットの生データ</summary>
    public byte[] RawData { get; init; } = Array.Empty<byte>();

    /// <summary>
    /// Keep-Alive パケットか否か (0x0A)。
    /// </summary>
    public bool IsKeepAlive => PacketType == 0x0A;

    /// <summary>
    /// 初回アナウンスパケットか否か (0x06)。
    /// </summary>
    public bool IsInitialAnnouncement => PacketType == 0x06;

    /// <summary>
    /// Keep-Alive パケットの最小サイズ。
    /// </summary>
    public const int MinKeepAliveSize = 0x36;

    /// <summary>
    /// 初回アナウンスパケットの最小サイズ。
    /// </summary>
    public const int MinInitialAnnouncementSize = 0x25;

    /// <summary>
    /// UDPパケットデータから DeviceAnnouncement を解析する。
    /// 
    /// Keep-Alive パケット (type 0x0A) のレイアウト (beat-link 準拠):
    ///   0x00-0x0A : ヘッダ (Qspt1WmJOL\0)
    ///   0x0A      : パケットタイプ (0x0A)
    ///   0x0C-0x1F : デバイス名 (20バイト)
    ///   0x1F      : 構造体長
    ///   0x21      : デバイス番号
    ///   0x24      : デバイスタイプ
    ///   0x26-0x2B : MACアドレス (6バイト)
    ///   0x2C-0x2F : IPアドレス (4バイト)
    ///
    /// 初回アナウンスパケット (type 0x06):
    ///   0x0C-0x1F : デバイス名
    ///   0x21      : デバイス番号 (まだ未確定の場合がある)
    ///   0x24      : デバイスタイプ
    /// </summary>
    public static DeviceAnnouncement? Parse(byte[] data, IPAddress? sourceAddress = null)
    {
        if (data == null || data.Length < MinInitialAnnouncementSize)
            return null;

        // ヘッダ検証
        if (!PacketUtil.ValidateHeader(data))
            return null;

        byte packetType = data[0x0A];

        // サポートするパケットタイプ: 0x06 (initial), 0x0A (keep-alive)
        if (packetType != 0x06 && packetType != 0x0A)
            return null;

        string deviceName = PacketUtil.ReadDeviceName(data, 0x0C, 20);
        byte deviceNumber = data.Length > 0x21 ? data[0x21] : (byte)0;

        // デバイスタイプ
        DeviceType deviceType = DeviceType.Unknown;
        if (data.Length > 0x24)
        {
            deviceType = Enum.IsDefined(typeof(DeviceType), data[0x24])
                ? (DeviceType)data[0x24]
                : DeviceType.Unknown;
        }

        // MACアドレス・IPアドレス (keep-alive パケットのみ)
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

    /// <summary>
    /// MACアドレスの文字列表現。
    /// </summary>
    public string MacAddressString => PacketUtil.FormatMacAddress(MacAddress);

    public override string ToString()
    {
        return $"DeviceAnnouncement[{DeviceName} #{DeviceNumber} Type:{DeviceType} IP:{IpAddress} MAC:{MacAddressString}]";
    }

    public override bool Equals(object? obj)
    {
        if (obj is not DeviceAnnouncement other) return false;
        return DeviceNumber == other.DeviceNumber &&
               DeviceName == other.DeviceName &&
               IpAddress.Equals(other.IpAddress);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(DeviceNumber, DeviceName, IpAddress);
    }
}

