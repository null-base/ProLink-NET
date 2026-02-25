using ProLink_NET.Models;

namespace ProLink_NET.Data;

/// <summary>
/// 特定プレイヤーのスロット上のトラックデータへの参照。
/// beat-link の DataReference.java に対応。
/// </summary>
public readonly record struct DataReference
{
    /// <summary>プレイヤー番号 (1-6)</summary>
    public byte PlayerNumber { get; init; }

    /// <summary>ソーススロット</summary>
    public TrackSourceSlot Slot { get; init; }

    /// <summary>rekordbox ID</summary>
    public uint RekordboxId { get; init; }

    public DataReference(byte playerNumber, TrackSourceSlot slot, uint rekordboxId)
    {
        PlayerNumber = playerNumber;
        Slot = slot;
        RekordboxId = rekordboxId;
    }

    /// <summary>CdjStatus からデータ参照を生成する。</summary>
    public static DataReference FromCdjStatus(CdjStatus status)
    {
        return new DataReference(status.DeviceNumber, status.TrackSource, status.RekordboxId);
    }

    public override string ToString() => $"DataRef[Player:{PlayerNumber} Slot:{Slot} ID:{RekordboxId}]";
}

