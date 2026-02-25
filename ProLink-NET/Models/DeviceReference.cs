namespace ProLink_NET.Models
{
    /// <summary>
    /// ネットワーク上のデバイスへの軽量な参照。
    /// </summary>
    public struct DeviceReference
    {
        public byte DeviceNumber { get; set; }
        public string DeviceName { get; set; }

        public DeviceReference(byte deviceNumber, string deviceName = "")
        {
            DeviceNumber = deviceNumber;
            DeviceName = deviceName ?? "";
        }

        public static DeviceReference FromAnnouncement(DeviceAnnouncement announcement)
        {
            return new DeviceReference(announcement.DeviceNumber, announcement.DeviceName);
        }

        public static DeviceReference FromUpdate(DeviceUpdate update)
        {
            return new DeviceReference(update.DeviceNumber, update.DeviceName);
        }

        public override string ToString() => $"Device#{DeviceNumber} ({DeviceName})";

        public override bool Equals(object obj)
        {
            if (!(obj is DeviceReference other)) return false;
            return DeviceNumber == other.DeviceNumber && DeviceName == other.DeviceName;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (DeviceNumber.GetHashCode() * 397) ^ (DeviceName != null ? DeviceName.GetHashCode() : 0);
            }
        }

        public static bool operator ==(DeviceReference left, DeviceReference right) => left.Equals(right);
        public static bool operator !=(DeviceReference left, DeviceReference right) => !left.Equals(right);
    }
}
