using ProLink_NET.Models;
using System.Net;

namespace ProLink_NET.Tests;

public class BeatParseTests
{
    [Fact]
    public void Parse_ValidBeatPacket_ReturnsBeat()
    {
        var data = TestPacketBuilder.CreateBeatPacket("CDJ-2000NXS2", 1, 12850, 0x100000, beatWithinBar: 3);
        var beat = Beat.Parse(data, IPAddress.Parse("192.168.1.10"));

        Assert.NotNull(beat);
        Assert.Equal("CDJ-2000NXS2", beat!.DeviceName);
        Assert.Equal(1, beat.DeviceNumber);
        Assert.Equal(128.5, beat.Bpm, 1);
        Assert.Equal(128.5, beat.EffectiveTempo, 1); // pitch = 1.0
        Assert.Equal(3, beat.BeatWithinBar);
        Assert.False(beat.IsMaster);
    }

    [Fact]
    public void Parse_MasterBeat_IsMasterTrue()
    {
        var data = TestPacketBuilder.CreateBeatPacket("CDJ-2000", 2, 12000, 0x100000, isMaster: true);
        var beat = Beat.Parse(data);

        Assert.NotNull(beat);
        Assert.True(beat!.IsMaster);
    }

    [Fact]
    public void Parse_PitchAffectsEffectiveTempo()
    {
        // pitch = 0x108000 → ~1.03125 → 120 * 1.03125 = 123.75
        uint pitch = 0x108000;
        var data = TestPacketBuilder.CreateBeatPacket("CDJ", 1, 12000, pitch);
        var beat = Beat.Parse(data);

        Assert.NotNull(beat);
        Assert.Equal(120.0, beat!.Bpm, 1);
        Assert.True(beat.EffectiveTempo > 120.0);
    }

    [Fact]
    public void Parse_TooShort_ReturnsNull()
    {
        var data = new byte[10];
        Assert.Null(Beat.Parse(data));
    }

    [Fact]
    public void Parse_WrongPacketType_ReturnsNull()
    {
        var data = TestPacketBuilder.CreatePacketWithHeader(0xA0, 0x29); // mixer type
        Assert.Null(Beat.Parse(data));
    }

    [Fact]
    public void Parse_InvalidHeader_ReturnsNull()
    {
        var data = new byte[0xA0];
        data[0] = 0xFF; // invalid header
        data[0x0A] = 0x28;
        Assert.Null(Beat.Parse(data));
    }

    [Fact]
    public void Parse_BeatWithinBar_OutOfRange_SetsToZero()
    {
        var data = TestPacketBuilder.CreateBeatPacket("CDJ", 1, 12000, 0x100000, beatWithinBar: 5);
        var beat = Beat.Parse(data);

        Assert.NotNull(beat);
        Assert.Equal(0, beat!.BeatWithinBar);
    }
}

public class CdjStatusParseTests
{
    [Fact]
    public void Parse_ValidCdjStatus_ReturnsStatus()
    {
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ-2000NXS2", 1, 12800, 0x100000,
            flagByte: 0x05, isMaster: true, isSynced: true, beatWithinBar: 2, trackNumber: 5);

        var status = CdjStatus.Parse(data, IPAddress.Parse("192.168.1.10"));

        Assert.NotNull(status);
        Assert.Equal("CDJ-2000NXS2", status!.DeviceName);
        Assert.Equal(1, status.DeviceNumber);
        Assert.Equal(128.0, status.Bpm, 1);
        Assert.Equal(128.0, status.EffectiveTempo, 1);
        Assert.True(status.IsPlaying);
        Assert.True(status.IsTempoMaster);
        Assert.True(status.IsSynced);
        Assert.Equal(2, status.BeatWithinBar);
        Assert.Equal(5, status.TrackNumber);
    }

    [Fact]
    public void Parse_Paused_IsPlayingFalse()
    {
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ", 1, 12000, 0x100000, flagByte: 0x04);
        var status = CdjStatus.Parse(data);

        Assert.NotNull(status);
        Assert.False(status!.IsPlaying);
        Assert.True(status.IsPaused);
        Assert.True(status.IsCued);
    }

    [Fact]
    public void Parse_Searching_IsSearchingTrue()
    {
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ", 1, 12000, 0x100000, flagByte: 0x09);
        var status = CdjStatus.Parse(data);

        Assert.NotNull(status);
        Assert.True(status!.IsSearching);
    }

    [Fact]
    public void Parse_TooShort_ReturnsNull()
    {
        var data = new byte[0x50];
        Assert.Null(CdjStatus.Parse(data));
    }

    [Fact]
    public void Parse_WrongPacketType_ReturnsNull()
    {
        var data = TestPacketBuilder.CreatePacketWithHeader(0xCC, 0x28);
        Assert.Null(CdjStatus.Parse(data));
    }

    [Fact]
    public void Parse_PitchAndBpm()
    {
        // BPM = 130, pitch +4% → effectiveTempo ≈ 135.2
        uint pitch = 0x10A3D7; // ~1.04
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ", 1, 13000, pitch);
        var status = CdjStatus.Parse(data);

        Assert.NotNull(status);
        Assert.Equal(130.0, status!.Bpm, 1);
        Assert.True(status.EffectiveTempo > 130.0);
    }

    [Fact]
    public void Parse_RekordboxIdAndTrackSource()
    {
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ", 1, 12000, 0x100000,
            rekordboxId: 999, trackSource: 0x03, trackType: 0x01);
        var status = CdjStatus.Parse(data);

        Assert.NotNull(status);
        Assert.Equal(999u, status!.RekordboxId);
        Assert.Equal(TrackSourceSlot.UsbSlot, status.TrackSource);
        Assert.Equal(TrackType.Rekordbox, status.TrackTypeValue);
    }
}

public class MixerStatusParseTests
{
    [Fact]
    public void Parse_ValidMixerStatus_ReturnsStatus()
    {
        var data = TestPacketBuilder.CreateMixerStatusPacket("DJM-900NXS2", 33, 12800, 0x100000, isMaster: true);
        var status = MixerStatus.Parse(data, IPAddress.Parse("192.168.1.5"));

        Assert.NotNull(status);
        Assert.Equal("DJM-900NXS2", status!.DeviceName);
        Assert.Equal(33, status.DeviceNumber);
        Assert.Equal(128.0, status.Bpm, 1);
        Assert.True(status.IsTempoMaster);
    }

    [Fact]
    public void Parse_NotMaster()
    {
        var data = TestPacketBuilder.CreateMixerStatusPacket("DJM", 33, 12000, 0x100000, isMaster: false);
        var status = MixerStatus.Parse(data);

        Assert.NotNull(status);
        Assert.False(status!.IsTempoMaster);
    }

    [Fact]
    public void Parse_TooShort_ReturnsNull()
    {
        Assert.Null(MixerStatus.Parse(new byte[0x20]));
    }

    [Fact]
    public void Parse_WrongPacketType_ReturnsNull()
    {
        var data = TestPacketBuilder.CreatePacketWithHeader(0x38, 0x0A);
        Assert.Null(MixerStatus.Parse(data));
    }
}

public class DeviceAnnouncementParseTests
{
    [Fact]
    public void Parse_KeepAlive_ReturnsAnnouncement()
    {
        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ-2000NXS2", 1,
            ip: IPAddress.Parse("192.168.1.10"));
        var ann = DeviceAnnouncement.Parse(data);

        Assert.NotNull(ann);
        Assert.Equal("CDJ-2000NXS2", ann!.DeviceName);
        Assert.Equal(1, ann.DeviceNumber);
        Assert.True(ann.IsKeepAlive);
        Assert.False(ann.IsInitialAnnouncement);
        Assert.Equal(DeviceType.Cdj, ann.DeviceType);
        Assert.Equal(IPAddress.Parse("192.168.1.10"), ann.IpAddress);
    }

    [Fact]
    public void Parse_InitialAnnouncement_ReturnsAnnouncement()
    {
        var data = TestPacketBuilder.CreateInitialAnnouncementPacket("XDJ-1000MK2", 3);
        var ann = DeviceAnnouncement.Parse(data);

        Assert.NotNull(ann);
        Assert.Equal("XDJ-1000MK2", ann!.DeviceName);
        Assert.Equal(3, ann.DeviceNumber);
        Assert.True(ann.IsInitialAnnouncement);
    }

    [Fact]
    public void Parse_MixerType()
    {
        var data = TestPacketBuilder.CreateKeepAlivePacket("DJM-900NXS2", 33, deviceType: 0x03);
        var ann = DeviceAnnouncement.Parse(data);

        Assert.NotNull(ann);
        Assert.Equal(DeviceType.Mixer, ann!.DeviceType);
    }

    [Fact]
    public void Parse_NullData_ReturnsNull()
    {
        Assert.Null(DeviceAnnouncement.Parse(null!));
    }

    [Fact]
    public void Parse_TooShort_ReturnsNull()
    {
        Assert.Null(DeviceAnnouncement.Parse(new byte[5]));
    }

    [Fact]
    public void Parse_InvalidHeader_ReturnsNull()
    {
        var data = new byte[0x36];
        data[0] = 0xFF;
        Assert.Null(DeviceAnnouncement.Parse(data));
    }

    [Fact]
    public void Parse_UnsupportedType_ReturnsNull()
    {
        var data = TestPacketBuilder.CreatePacketWithHeader(0x36, 0xFF);
        Assert.Null(DeviceAnnouncement.Parse(data));
    }

    [Fact]
    public void Parse_MacAddress_ReadsCorrectly()
    {
        byte[] mac = { 0x11, 0x22, 0x33, 0x44, 0x55, 0x66 };
        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ", 1, mac: mac);
        var ann = DeviceAnnouncement.Parse(data);

        Assert.NotNull(ann);
        Assert.Equal(mac, ann!.MacAddress);
        Assert.Equal("11:22:33:44:55:66", ann.MacAddressString);
    }
}

