using ProLink_NET.Util;
using System.Net;

namespace ProLink_NET.Tests;

public class PacketUtilTests
{
    [Fact]
    public void ValidateHeader_ValidHeader_ReturnsTrue()
    {
        var data = new byte[20];
        PacketUtil.WriteHeader(data);
        Assert.True(PacketUtil.ValidateHeader(data));
    }

    [Fact]
    public void ValidateHeader_InvalidHeader_ReturnsFalse()
    {
        var data = new byte[20];
        data[0] = 0xFF;
        Assert.False(PacketUtil.ValidateHeader(data));
    }

    [Fact]
    public void ValidateHeader_TooShort_ReturnsFalse()
    {
        var data = new byte[5];
        Assert.False(PacketUtil.ValidateHeader(data));
    }

    [Fact]
    public void ValidateHeader_EmptyArray_ReturnsFalse()
    {
        Assert.False(PacketUtil.ValidateHeader(Array.Empty<byte>()));
    }

    [Fact]
    public void ReadUInt16BE_ReadsCorrectly()
    {
        byte[] data = { 0x00, 0x00, 0x30, 0x39 }; // 12345 at offset 2
        Assert.Equal(0x3039, PacketUtil.ReadUInt16BE(data, 2));
    }

    [Fact]
    public void ReadUInt32BE_ReadsCorrectly()
    {
        byte[] data = { 0x00, 0x01, 0x00, 0x00 };
        Assert.Equal(0x00010000u, PacketUtil.ReadUInt32BE(data, 0));
    }

    [Fact]
    public void WriteAndReadUInt16BE_Roundtrip()
    {
        var data = new byte[4];
        PacketUtil.WriteUInt16BE(data, 1, 0xABCD);
        Assert.Equal(0xABCD, PacketUtil.ReadUInt16BE(data, 1));
    }

    [Fact]
    public void WriteAndReadUInt32BE_Roundtrip()
    {
        var data = new byte[8];
        PacketUtil.WriteUInt32BE(data, 2, 0xDEADBEEF);
        Assert.Equal(0xDEADBEEFu, PacketUtil.ReadUInt32BE(data, 2));
    }

    [Fact]
    public void PitchToMultiplier_NormalPitch_Returns1()
    {
        // 0x100000 = normal speed (100%)
        Assert.Equal(1.0, PacketUtil.PitchToMultiplier(0x100000), 6);
    }

    [Fact]
    public void PitchToMultiplier_DoublePitch()
    {
        Assert.Equal(2.0, PacketUtil.PitchToMultiplier(0x200000), 6);
    }

    [Fact]
    public void PitchToMultiplier_HalfPitch()
    {
        Assert.Equal(0.5, PacketUtil.PitchToMultiplier(0x80000), 6);
    }

    [Fact]
    public void PitchToPercentage_NormalPitch_ReturnsZero()
    {
        Assert.Equal(0.0, PacketUtil.PitchToPercentage(0x100000), 6);
    }

    [Fact]
    public void RawBpmToDouble_ConvertsBpmCorrectly()
    {
        Assert.Equal(128.5, PacketUtil.RawBpmToDouble(12850), 2);
        Assert.Equal(120.0, PacketUtil.RawBpmToDouble(12000), 2);
        Assert.Equal(0.0, PacketUtil.RawBpmToDouble(0), 2);
    }

    [Fact]
    public void ReadDeviceName_ReadsCorrectly()
    {
        var data = new byte[30];
        PacketUtil.WriteDeviceName(data, 5, "CDJ-2000NXS2");
        string name = PacketUtil.ReadDeviceName(data, 5, 20);
        Assert.Equal("CDJ-2000NXS2", name);
    }

    [Fact]
    public void ReadDeviceName_HandlesNullTermination()
    {
        var data = new byte[30];
        data[5] = (byte)'A';
        data[6] = (byte)'B';
        data[7] = 0; // null terminator
        data[8] = (byte)'C'; // should be ignored
        string name = PacketUtil.ReadDeviceName(data, 5, 20);
        Assert.Equal("AB", name);
    }

    [Fact]
    public void ReadIPAddress_ReadsCorrectly()
    {
        byte[] data = { 0, 0, 0, 0, 192, 168, 1, 100 };
        var ip = PacketUtil.ReadIPAddress(data, 4);
        Assert.Equal(IPAddress.Parse("192.168.1.100"), ip);
    }

    [Fact]
    public void ReadMacAddress_ReadsCorrectly()
    {
        byte[] data = { 0, 0, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF };
        var mac = PacketUtil.ReadMacAddress(data, 2);
        Assert.Equal(new byte[] { 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF }, mac);
    }

    [Fact]
    public void FormatMacAddress_FormatsCorrectly()
    {
        byte[] mac = { 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF };
        Assert.Equal("AA:BB:CC:DD:EE:FF", PacketUtil.FormatMacAddress(mac));
    }

    [Fact]
    public void FormatMacAddress_NullInput_ReturnsQuestionMarks()
    {
        Assert.Equal("??:??:??:??:??:??", PacketUtil.FormatMacAddress(null!));
    }

    [Fact]
    public void GetPacketType_ReturnsCorrectType()
    {
        var data = new byte[20];
        data[0x0A] = 0x28;
        Assert.Equal(0x28, PacketUtil.GetPacketType(data));
    }

    [Fact]
    public void GetPacketType_TooShort_ReturnsZero()
    {
        var data = new byte[5];
        Assert.Equal(0, PacketUtil.GetPacketType(data));
    }

    [Fact]
    public void WriteHeader_WritesCorrectBytes()
    {
        var data = new byte[20];
        PacketUtil.WriteHeader(data);
        Assert.Equal(PacketUtil.ProLinkHeader, data[..PacketUtil.ProLinkHeader.Length]);
    }
}

