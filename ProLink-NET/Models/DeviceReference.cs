namespace ProLink_NET.Models;

/// <summary>
/// ネットワーク上のデバイスへの軽量な参照。
/// beat-link の DeviceReference に対応。
/// Dictionary キー等で使用できるよう、値の等価性を実装。
/// </summary>
public readonly record struct DeviceReference
{
    /// <summary>デバイス番号 (1-6)</summary>
    public byte DeviceNumber { get; init; }

    /// <summary>デバイス名</summary>
    public string DeviceName { get; init; }

    public DeviceReference(byte deviceNumber, string deviceName = "")
    {
        DeviceNumber = deviceNumber;
        DeviceName = deviceName;
    }

    /// <summary>DeviceAnnouncement から DeviceReference を生成する。</summary>
    public static DeviceReference FromAnnouncement(DeviceAnnouncement announcement)
    {
        return new DeviceReference(announcement.DeviceNumber, announcement.DeviceName);
    }

    /// <summary>DeviceUpdate から DeviceReference を生成する。</summary>
    public static DeviceReference FromUpdate(DeviceUpdate update)
    {
        return new DeviceReference(update.DeviceNumber, update.DeviceName);
    }

    public override string ToString() => $"Device#{DeviceNumber} ({DeviceName})";
}

