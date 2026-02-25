using System;
using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models
{
    /// <summary>
    /// ミキサー (DJM) のステータスパケットを表すクラス。
    /// </summary>
    public class MixerStatus : DeviceUpdate
    {
        /// <summary>ミキサーステータスパケットの最小サイズ</summary>
        public const int MinPacketSize = 0x38;

        /// <summary>テンポマスターか否か</summary>
        public bool IsTempoMaster { get; }

        /// <summary>トラックのBPM (100倍の生値)</summary>
        public ushort RawBpm { get; }

        /// <summary>BPM</summary>
        public double Bpm => PacketUtil.RawBpmToDouble(RawBpm);

        /// <summary>ピッチ生値</summary>
        public uint Pitch { get; }

        /// <summary>実効テンポ</summary>
        public double EffectiveTempo => Bpm * PacketUtil.PitchToMultiplier(Pitch);

        private MixerStatus(byte[] rawData, string deviceName, byte deviceNumber, IPAddress address,
            bool isTempoMaster, ushort rawBpm, uint pitch)
            : base(rawData, deviceName, deviceNumber, address)
        {
            IsTempoMaster = isTempoMaster;
            RawBpm = rawBpm;
            Pitch = pitch;
        }

        /// <summary>
        /// ミキサーステータスパケットをパースする。
        /// 
        /// beat-link MixerStatus.java に基づくオフセット:
        ///   0x0A      : パケットタイプ (0x29)
        ///   0x0C-0x1F : デバイス名
        ///   0x21      : デバイス番号
        ///   0x27      : マスターフラグ
        ///   0x2E-0x2F : BPM (100倍整数)
        ///   0x30-0x33 : ピッチ
        /// </summary>
        public static MixerStatus Parse(byte[] data, IPAddress sourceAddress = null)
        {
            if (data == null || data.Length < MinPacketSize)
                return null;
            if (!PacketUtil.ValidateHeader(data))
                return null;

            byte packetType = data[0x0A];
            if (packetType != 0x29)
                return null;

            string deviceName = PacketUtil.ReadDeviceName(data, 0x0C, 20);
            byte deviceNumber = data[0x21];
            bool isTempoMaster = data[0x27] != 0;
            ushort rawBpm = PacketUtil.ReadUInt16BE(data, 0x2E);
            uint rawPitch = PacketUtil.ReadUInt32BE(data, 0x30);

            return new MixerStatus(
                data, deviceName, deviceNumber, sourceAddress ?? IPAddress.None,
                isTempoMaster, rawBpm, rawPitch);
        }

        public override string ToString()
        {
            string master = IsTempoMaster ? " [MASTER]" : "";
            return $"MixerStatus[{DeviceName} #{DeviceNumber}{master} BPM:{EffectiveTempo:F2}]";
        }
    }
}
