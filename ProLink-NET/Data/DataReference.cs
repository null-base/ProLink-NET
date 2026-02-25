using System;
using ProLink_NET.Models;

namespace ProLink_NET.Data
{
    /// <summary>
    /// 特定プレイヤーのスロット上のトラックデータへの参照。
    /// </summary>
    public struct DataReference
    {
        public byte PlayerNumber { get; set; }
        public TrackSourceSlot Slot { get; set; }
        public uint RekordboxId { get; set; }

        public DataReference(byte playerNumber, TrackSourceSlot slot, uint rekordboxId)
        {
            PlayerNumber = playerNumber;
            Slot = slot;
            RekordboxId = rekordboxId;
        }

        public static DataReference FromCdjStatus(CdjStatus status)
        {
            return new DataReference(status.DeviceNumber, status.TrackSource, status.RekordboxId);
        }

        public override string ToString() => $"DataRef[Player:{PlayerNumber} Slot:{Slot} ID:{RekordboxId}]";

        public override bool Equals(object obj)
        {
            if (!(obj is DataReference other)) return false;
            return PlayerNumber == other.PlayerNumber && Slot == other.Slot && RekordboxId == other.RekordboxId;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = PlayerNumber.GetHashCode();
                hash = hash * 397 ^ Slot.GetHashCode();
                hash = hash * 397 ^ RekordboxId.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(DataReference left, DataReference right) => left.Equals(right);
        public static bool operator !=(DataReference left, DataReference right) => !left.Equals(right);
    }
}
