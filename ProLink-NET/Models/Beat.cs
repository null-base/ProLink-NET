using System;
using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models
{
    /// <summary>
    /// ビートパケットを表すクラス。
    /// beat-link の Beat.java に対応。
    /// </summary>
    public class Beat : DeviceUpdate
    {
        public const int MinPacketSize = 0x60;

        public double Bpm { get; }
        public uint Pitch { get; }
        public double EffectiveTempo { get; }
        public int BeatWithinBar { get; }
        public long BeatNumber { get; }
        public bool IsMaster { get; }

        private Beat(byte[] rawData, string deviceName, byte deviceNumber, IPAddress address,
            double bpm, uint pitch, double effectiveTempo, int beatWithinBar, long beatNumber, bool isMaster)
            : base(rawData, deviceName, deviceNumber, address)
        {
            Bpm = bpm;
            Pitch = pitch;
            EffectiveTempo = effectiveTempo;
            BeatWithinBar = beatWithinBar;
            BeatNumber = beatNumber;
            IsMaster = isMaster;
        }

        public static Beat Parse(byte[] data, IPAddress sourceAddress = null)
        {
            if (data == null || data.Length < MinPacketSize)
                return null;
            if (!PacketUtil.ValidateHeader(data))
                return null;

            byte packetType = data[0x0A];
            if (packetType != 0x28)
                return null;

            string deviceName = PacketUtil.ReadDeviceName(data, 0x0B, 20);
            byte deviceNumber = data[0x21];

            ushort rawBpm = PacketUtil.ReadUInt16BE(data, 0x5A);
            double bpm = PacketUtil.RawBpmToDouble(rawBpm);

            uint rawPitch = PacketUtil.ReadUInt32BE(data, 0x54);
            double pitchMultiplier = PacketUtil.PitchToMultiplier(rawPitch);
            double effectiveTempo = bpm * pitchMultiplier;

            int beatWithinBar = data[0x5C];
            if (beatWithinBar < 1 || beatWithinBar > 4)
                beatWithinBar = 0;

            long beatNumber = 0;

            bool isMaster = false;
            if (data.Length > 0x9F)
            {
                isMaster = data[0x9F] != 0;
            }

            return new Beat(
                data, deviceName, deviceNumber, sourceAddress ?? IPAddress.None,
                bpm, rawPitch, effectiveTempo, beatWithinBar, beatNumber, isMaster);
        }

        public override string ToString()
        {
            return $"Beat[{DeviceName} #{DeviceNumber} BPM:{Bpm:F2} Pitch:{PacketUtil.PitchToPercentage(Pitch):+0.00;-0.00}% " +
                   $"BeatInBar:{BeatWithinBar} Master:{IsMaster}]";
        }
    }
}
