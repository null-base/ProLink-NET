using System;
using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models
{
    /// <summary>
    /// CDJ/XDJ のステータスパケットを表すクラス。
    /// beat-link の CdjStatus.java に対応。
    /// </summary>
    public class CdjStatus : DeviceUpdate
    {
        public const int MinPacketSize = 0xCC;

        public bool IsPlaying { get; }
        public bool IsTempoMaster { get; }
        public bool IsSynced { get; }
        public bool IsOnAir { get; }
        public bool IsLooping { get; }
        public bool IsCued { get; }
        public bool IsSearching { get; }
        public bool IsPaused => !IsPlaying;
        public PlayState PlayState { get; }

        public ushort TrackNumber { get; }
        public uint RekordboxId { get; }
        public TrackSourceSlot TrackSource { get; }
        public TrackType TrackTypeValue { get; }

        public ushort RawBpm { get; }
        public double Bpm => PacketUtil.RawBpmToDouble(RawBpm);
        public uint Pitch { get; }
        public double PitchMultiplier => PacketUtil.PitchToMultiplier(Pitch);
        public double EffectiveTempo => Bpm * PitchMultiplier;
        public double PitchPercentage => PacketUtil.PitchToPercentage(Pitch);

        public uint BeatNumber { get; }
        public int BeatWithinBar { get; }
        public ushort BeatsUntilCue { get; }
        public byte PacketBytes_F => RawData.Length > 0x89 ? RawData[0x89] : (byte)0;

        public byte PlayState1 { get; }
        public byte PlayState2 { get; }
        public byte PlayState3 { get; }

        private CdjStatus(byte[] rawData, string deviceName, byte deviceNumber, IPAddress address,
            bool isPlaying, bool isTempoMaster, bool isSynced, bool isOnAir, bool isLooping, bool isCued, bool isSearching,
            PlayState playState,
            ushort trackNumber, uint rekordboxId, TrackSourceSlot trackSource, TrackType trackType,
            ushort rawBpm, uint pitch,
            uint beatNumber, int beatWithinBar, ushort beatsUntilCue,
            byte playState1, byte playState2, byte playState3)
            : base(rawData, deviceName, deviceNumber, address)
        {
            IsPlaying = isPlaying;
            IsTempoMaster = isTempoMaster;
            IsSynced = isSynced;
            IsOnAir = isOnAir;
            IsLooping = isLooping;
            IsCued = isCued;
            IsSearching = isSearching;
            PlayState = playState;
            TrackNumber = trackNumber;
            RekordboxId = rekordboxId;
            TrackSource = trackSource;
            TrackTypeValue = trackType;
            RawBpm = rawBpm;
            Pitch = pitch;
            BeatNumber = beatNumber;
            BeatWithinBar = beatWithinBar;
            BeatsUntilCue = beatsUntilCue;
            PlayState1 = playState1;
            PlayState2 = playState2;
            PlayState3 = playState3;
        }

        public static CdjStatus Parse(byte[] data, IPAddress sourceAddress = null)
        {
            if (data == null || data.Length < MinPacketSize)
                return null;
            if (!PacketUtil.ValidateHeader(data))
                return null;

            byte packetType = data[0x0A];
            if (packetType != 0x0A)
                return null;

            string deviceName = PacketUtil.ReadDeviceName(data, 0x0C, 20);
            byte deviceNumber = data[0x21];

            var trackSource = (TrackSourceSlot)data[0x27];
            var trackType = (TrackType)data[0x28];
            ushort trackNumber = PacketUtil.ReadUInt16BE(data, 0x32);
            uint rekordboxId = PacketUtil.ReadUInt32BE(data, 0x2C);

            byte playState1 = data[0x6E];
            byte playState2 = data[0x7E];
            byte flagByte = data[0x89];

            bool isPlaying = (flagByte & 0x01) != 0 && flagByte >= 0x04;
            bool isTempoMaster = data[0x8B] != 0;
            bool isSynced = data[0x8E] != 0;
            bool isOnAir = (data[0x89] & 0x08) != 0;
            bool isLooping = (playState1 & 0x04) != 0;
            bool isCued = flagByte == 0x04 || flagByte == 0x06;
            bool isSearching = flagByte == 0x09;

            PlayState playState = Enum.IsDefined(typeof(PlayState), flagByte)
                ? (PlayState)flagByte
                : PlayState.Unknown;

            ushort rawBpm = PacketUtil.ReadUInt16BE(data, 0x92);
            uint rawPitch = PacketUtil.ReadUInt32BE(data, 0x98);

            int beatWithinBar = data[0xA0];
            if (beatWithinBar < 1 || beatWithinBar > 4)
                beatWithinBar = 0;

            ushort beatsUntilCue = PacketUtil.ReadUInt16BE(data, 0xA4);
            uint beatNumber = PacketUtil.ReadUInt32BE(data, 0xA6);

            return new CdjStatus(
                data, deviceName, deviceNumber, sourceAddress ?? IPAddress.None,
                isPlaying, isTempoMaster, isSynced, isOnAir, isLooping, isCued, isSearching,
                playState,
                trackNumber, rekordboxId, trackSource, trackType,
                rawBpm, rawPitch,
                beatNumber, beatWithinBar, beatsUntilCue,
                flagByte, playState1, playState2);
        }

        public override string ToString()
        {
            string state = IsPlaying ? "PLAYING" : IsCued ? "CUED" : "PAUSED";
            string master = IsTempoMaster ? " [MASTER]" : "";
            return $"CdjStatus[{DeviceName} #{DeviceNumber} {state}{master} BPM:{EffectiveTempo:F2} Track:{TrackNumber} Beat:{BeatWithinBar}/4]";
        }
    }

    public enum TrackSourceSlot : byte
    {
        Unknown = 0x00,
        CdSlot = 0x01,
        SdSlot = 0x02,
        UsbSlot = 0x03,
        Collection = 0x04,
    }

    public enum TrackType : byte
    {
        Unknown = 0x00,
        Rekordbox = 0x01,
        Cd = 0x05,
    }
}
