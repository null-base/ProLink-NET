namespace ProLink_NET.Models;

/// <summary>
/// Pro DJ Link ネットワーク上のデバイスの種類を定義します。
/// beat-link の DeviceReference / CdjStatus.TrackType 等に対応。
/// </summary>
public enum DeviceType : byte
{
    /// <summary>不明なデバイス</summary>
    Unknown = 0x00,

    /// <summary>CDJ / XDJ などのプレイヤー</summary>
    Cdj = 0x01,

    /// <summary>DJM シリーズなどのミキサー</summary>
    Mixer = 0x03,

    /// <summary>PC/Mac 上の rekordbox</summary>
    Rekordbox = 0x04,
}

