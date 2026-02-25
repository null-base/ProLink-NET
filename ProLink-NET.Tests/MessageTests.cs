using System;
using System.IO;
using Xunit;
using ProLink_NET.DbServer;

namespace ProLink_NET.Tests
{

public class MessageTests
{
    [Fact]
    public void Message_SerializeDeserialize_Roundtrip()
    {
        var msg = new Message(42, MessageType.MetadataRequest,
            new NumberField(1),
            new NumberField(3),
            new NumberField(12345));

        byte[] bytes = msg.ToBytes();
        var deserialized = Message.FromBytes(bytes);

        Assert.Equal(42u, deserialized.TransactionId);
        Assert.Equal(MessageType.MetadataRequest, deserialized.Type);
        Assert.Equal(3, deserialized.Arguments.Count);
        Assert.Equal(1u, deserialized.GetNumberArg(0)?.Value);
        Assert.Equal(3u, deserialized.GetNumberArg(1)?.Value);
        Assert.Equal(12345u, deserialized.GetNumberArg(2)?.Value);
    }

    [Fact]
    public void Message_WithMixedFieldTypes()
    {
        var msg = new Message(1, MessageType.Setup,
            new NumberField(5),
            new StringField("ProLink-NET"),
            new BinaryField(new byte[] { 0x01, 0x02, 0x03 }));

        byte[] bytes = msg.ToBytes();
        var deserialized = Message.FromBytes(bytes);

        Assert.Equal(3, deserialized.Arguments.Count);
        Assert.IsType<NumberField>(deserialized.Arguments[0]);
        Assert.IsType<StringField>(deserialized.Arguments[1]);
        Assert.IsType<BinaryField>(deserialized.Arguments[2]);

        Assert.Equal(5u, deserialized.GetNumberArg(0)?.Value);
        Assert.Equal("ProLink-NET", deserialized.GetStringArg(1)?.Value);
        Assert.Equal(new byte[] { 0x01, 0x02, 0x03 }, deserialized.GetBinaryArg(2)?.Value);
    }

    [Fact]
    public void Message_EmptyArguments()
    {
        var msg = new Message(99, MessageType.Setup);
        byte[] bytes = msg.ToBytes();
        var deserialized = Message.FromBytes(bytes);

        Assert.Equal(99u, deserialized.TransactionId);
        Assert.Empty(deserialized.Arguments);
    }

    [Fact]
    public void Message_MagicHeader_IsCorrect()
    {
        var msg = new Message(1, MessageType.Setup, new NumberField(0));
        byte[] bytes = msg.ToBytes();

        // First 4 bytes = magic header 0x872349AE
        Assert.Equal(0x87, bytes[0]);
        Assert.Equal(0x23, bytes[1]);
        Assert.Equal(0x49, bytes[2]);
        Assert.Equal(0xAE, bytes[3]);
    }

    [Fact]
    public void Message_InvalidMagicHeader_ThrowsOnRead()
    {
        byte[] badData = new byte[100];
        badData[0] = 0xFF; // wrong magic
        Assert.Throws<InvalidDataException>(() => Message.FromBytes(badData));
    }

    [Fact]
    public void Message_GetTypedArg_WrongType_ReturnsNull()
    {
        var msg = new Message(1, MessageType.Setup,
            new NumberField(42),
            new StringField("hello"));

        Assert.Null(msg.GetStringArg(0)); // NumberField → GetStringArg → null
        Assert.Null(msg.GetNumberArg(1)); // StringField → GetNumberArg → null
        Assert.Null(msg.GetBinaryArg(0));
    }

    [Fact]
    public void Message_GetTypedArg_OutOfRange_ReturnsNull()
    {
        var msg = new Message(1, MessageType.Setup, new NumberField(42));

        Assert.Null(msg.GetNumberArg(5));
        Assert.Null(msg.GetStringArg(5));
        Assert.Null(msg.GetBinaryArg(5));
    }

    [Fact]
    public void Message_TransactionId_Preserved()
    {
        var msg = new Message(0xFFFFFFFF, MessageType.Setup);
        var deserialized = Message.FromBytes(msg.ToBytes());
        Assert.Equal(0xFFFFFFFFu, deserialized.TransactionId);
    }

    [Fact]
    public void Message_ToString_ContainsInfo()
    {
        var msg = new Message(42, MessageType.MetadataRequest,
            new NumberField(1), new NumberField(2));
        string str = msg.ToString();

        Assert.Contains("42", str);
        Assert.Contains("MetadataRequest", str);
        Assert.Contains("2", str);
    }
}
}
