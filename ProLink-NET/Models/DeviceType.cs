namespace ProLink_NET.Models
{
    /// <summary>
    /// Pro DJ Link ネットワーク上のデバイスの種類を定義します。
    /// </summary>
    public enum DeviceType : byte
    {
        Unknown = 0x00,
        Cdj = 0x01,
        Mixer = 0x03,
        Rekordbox = 0x04,
    }
}
