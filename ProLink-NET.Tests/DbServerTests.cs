using ProLink_NET.DbServer;
using System.Net;

namespace ProLink_NET.Tests;

public class DbClientTests
{
    [Fact]
    public void Constructor_SetsProperties()
    {
        var client = new DbClient(IPAddress.Parse("192.168.1.10"), 1, 5);

        Assert.Equal(IPAddress.Parse("192.168.1.10"), client.RemoteAddress);
        Assert.Equal(1, client.RemoteDeviceNumber);
        Assert.Equal(5, client.LocalDeviceNumber);
        Assert.False(client.IsConnected);

        client.Dispose();
    }

    [Fact]
    public void NextTransactionId_Increments()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);

        var id1 = client.NextTransactionId();
        var id2 = client.NextTransactionId();
        var id3 = client.NextTransactionId();

        Assert.Equal(1u, id1);
        Assert.Equal(2u, id2);
        Assert.Equal(3u, id3);

        client.Dispose();
    }

    [Fact]
    public void BuildMetadataRequest_CreatesCorrectMessage()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);

        var msg = client.BuildMetadataRequest(1, TrackSourceSlotId.UsbSlot, 12345);

        Assert.Equal(MessageType.MetadataRequest, msg.Type);
        Assert.Equal(3, msg.Arguments.Count);
        Assert.Equal(1u, msg.GetNumberArg(0)?.Value);
        Assert.Equal((uint)TrackSourceSlotId.UsbSlot, msg.GetNumberArg(1)?.Value);
        Assert.Equal(12345u, msg.GetNumberArg(2)?.Value);

        client.Dispose();
    }

    [Fact]
    public void BuildArtRequest_CreatesCorrectMessage()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);
        var msg = client.BuildArtRequest(2, TrackSourceSlotId.SdSlot, 999);

        Assert.Equal(MessageType.AlbumArtRequest, msg.Type);
        Assert.Equal(3, msg.Arguments.Count);
        Assert.Equal(2u, msg.GetNumberArg(0)?.Value);
        Assert.Equal((uint)TrackSourceSlotId.SdSlot, msg.GetNumberArg(1)?.Value);
        Assert.Equal(999u, msg.GetNumberArg(2)?.Value);

        client.Dispose();
    }

    [Fact]
    public void BuildBeatGridRequest_CreatesCorrectMessage()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);
        var msg = client.BuildBeatGridRequest(1, TrackSourceSlotId.UsbSlot, 555);

        Assert.Equal(MessageType.BeatGridRequest, msg.Type);
        Assert.Equal(3, msg.Arguments.Count);
        Assert.Equal(555u, msg.GetNumberArg(2)?.Value);

        client.Dispose();
    }

    [Fact]
    public void BuildWaveformPreviewRequest_CreatesCorrectMessage()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);
        var msg = client.BuildWaveformPreviewRequest(3, TrackSourceSlotId.CdSlot, 777);

        Assert.Equal(MessageType.WaveformPreviewRequest, msg.Type);
        Assert.Equal(3, msg.Arguments.Count);

        client.Dispose();
    }

    [Fact]
    public void BuildWaveformDetailRequest_CreatesCorrectMessage()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);
        var msg = client.BuildWaveformDetailRequest(1, TrackSourceSlotId.UsbSlot, 888);

        Assert.Equal(MessageType.WaveformDetailRequest, msg.Type);
        Assert.Equal(3, msg.Arguments.Count);
        Assert.Equal(888u, msg.GetNumberArg(2)?.Value);

        client.Dispose();
    }

    [Fact]
    public void Dispose_NoException()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);
        client.Dispose();
        // No exception should occur
    }

    [Fact]
    public void TransactionIds_AreSequential_AcrossMultipleBuilds()
    {
        var client = new DbClient(IPAddress.Loopback, 1, 5);

        var msg1 = client.BuildMetadataRequest(1, TrackSourceSlotId.UsbSlot, 1);
        var msg2 = client.BuildArtRequest(1, TrackSourceSlotId.UsbSlot, 2);
        var msg3 = client.BuildBeatGridRequest(1, TrackSourceSlotId.UsbSlot, 3);

        Assert.Equal(msg1.TransactionId + 1, msg2.TransactionId);
        Assert.Equal(msg2.TransactionId + 1, msg3.TransactionId);

        client.Dispose();
    }
}

public class MessageTypeTests
{
    [Fact]
    public void MessageType_Values_AreDistinct()
    {
        // Basic sanity check that key message types have expected values
        Assert.Equal((ushort)0x0000, (ushort)MessageType.Setup);
        Assert.Equal((ushort)0x2002, (ushort)MessageType.MetadataRequest);
        Assert.Equal((ushort)0x2003, (ushort)MessageType.AlbumArtRequest);
    }
}

