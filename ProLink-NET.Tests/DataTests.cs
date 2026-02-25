using ProLink_NET.Data;
using ProLink_NET.DbServer;

namespace ProLink_NET.Tests;

public class TrackMetadataTests
{
    [Fact]
    public void Create_ManualConstruction_Works()
    {
        var metadata = TrackMetadata.Create(
            rekordboxId: 123,
            title: "Test Track",
            artist: "Test Artist",
            album: "Test Album",
            duration: 240,
            bpm: 12800,
            genre: "Techno",
            comment: "Great track");

        Assert.Equal(123u, metadata.RekordboxId);
        Assert.Equal("Test Track", metadata.Title);
        Assert.Equal("Test Artist", metadata.Artist?.Label);
        Assert.Equal("Test Album", metadata.Album?.Label);
        Assert.Equal("Techno", metadata.Genre?.Label);
        Assert.Equal("Great track", metadata.Comment);
        Assert.Equal(240, metadata.Duration);
        Assert.Equal(128.0, metadata.BpmValue, 1);
    }

    [Fact]
    public void Create_NullOptionalFields_SetsNull()
    {
        var metadata = TrackMetadata.Create(1, "Title");

        Assert.Null(metadata.Artist);
        Assert.Null(metadata.Album);
        Assert.Null(metadata.Genre);
        Assert.Null(metadata.Comment);
    }

    [Fact]
    public void ParseFromMenuItems_EmptyList_ReturnsNull()
    {
        Assert.Null(TrackMetadata.ParseFromMenuItems(new List<Message>()));
        Assert.Null(TrackMetadata.ParseFromMenuItems(null!));
    }

    [Fact]
    public void ParseFromMenuItems_TitleItem_ExtractsTitle()
    {
        var menuItems = new List<Message>
        {
            new Message(1, MessageType.MenuItem,
                new NumberField(0x01), // type = Title
                new StringField("My Track"),
                new StringField(""))
        };

        var metadata = TrackMetadata.ParseFromMenuItems(menuItems);

        Assert.NotNull(metadata);
        Assert.Equal("My Track", metadata!.Title);
    }

    [Fact]
    public void ParseFromMenuItems_MultipleItems_ExtractsAll()
    {
        var menuItems = new List<Message>
        {
            new Message(1, MessageType.MenuItem,
                new NumberField(0x01), new StringField("Track Title"), new StringField("")),
            new Message(2, MessageType.MenuItem,
                new NumberField(0x02), new StringField("Artist Name"), new StringField("")),
            new Message(3, MessageType.MenuItem,
                new NumberField(0x03), new StringField("Album Name"), new StringField("")),
            new Message(4, MessageType.MenuItem,
                new NumberField(0x06), new StringField("Techno"), new StringField("")),
            new Message(5, MessageType.MenuItem,
                new NumberField(0x0A), new StringField("Am"), new StringField("")),
            new Message(6, MessageType.MenuItem,
                new NumberField(0x23), new StringField("Nice one"), new StringField("")),
        };

        var metadata = TrackMetadata.ParseFromMenuItems(menuItems);

        Assert.NotNull(metadata);
        Assert.Equal("Track Title", metadata!.Title);
        Assert.Equal("Artist Name", metadata.Artist?.Label);
        Assert.Equal("Album Name", metadata.Album?.Label);
        Assert.Equal("Techno", metadata.Genre?.Label);
        Assert.Equal("Am", metadata.Key?.Label);
        Assert.Equal("Nice one", metadata.Comment);
    }

    [Fact]
    public void ToString_ContainsRelevantInfo()
    {
        var metadata = TrackMetadata.Create(1, "Hello World", "DJ Test", duration: 180, bpm: 12800);
        string str = metadata.ToString();

        Assert.Contains("Hello World", str);
        Assert.Contains("DJ Test", str);
        Assert.Contains("128.0", str);
    }

    [Fact]
    public void BpmValue_CalculatesCorrectly()
    {
        var metadata = new TrackMetadata { Bpm = 12850 };
        Assert.Equal(128.5, metadata.BpmValue, 1);
    }
}

public class WaveformTests
{
    [Fact]
    public void WaveformPreview_GetHeight_ReturnsLower5Bits()
    {
        byte[] data = { 0b11111111, 0b00010101 };
        var preview = WaveformPreview.Create(data);

        Assert.Equal(0x1F, preview.GetHeight(0)); // all 5 bits = 31
        Assert.Equal(0x15, preview.GetHeight(1)); // 10101 = 21
    }

    [Fact]
    public void WaveformPreview_GetColor_ReturnsUpper3Bits()
    {
        byte[] data = { 0b11100000, 0b01000000 };
        var preview = WaveformPreview.Create(data);

        Assert.Equal(7, preview.GetColor(0)); // 111 = 7
        Assert.Equal(2, preview.GetColor(1)); // 010 = 2
    }

    [Fact]
    public void WaveformPreview_OutOfRange_ReturnsZero()
    {
        var preview = WaveformPreview.Create(new byte[] { 0xFF });
        Assert.Equal(0, preview.GetHeight(-1));
        Assert.Equal(0, preview.GetHeight(5));
        Assert.Equal(0, preview.GetColor(-1));
    }

    [Fact]
    public void WaveformPreview_Parse_NullReturnsNull()
    {
        Assert.Null(WaveformPreview.Parse(null!));
        Assert.Null(WaveformPreview.Parse(Array.Empty<byte>()));
    }

    [Fact]
    public void WaveformDetail_FrameCount_CalculatesCorrectly()
    {
        var detail = WaveformDetail.Create(new byte[200]);
        Assert.Equal(100, detail.FrameCount);
    }

    [Fact]
    public void WaveformDetail_Parse_NullReturnsNull()
    {
        Assert.Null(WaveformDetail.Parse(null!));
        Assert.Null(WaveformDetail.Parse(new byte[0]));
    }
}

public class AlbumArtTests
{
    [Fact]
    public void Parse_JpegData_DetectsCorrectMime()
    {
        byte[] data = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        var art = AlbumArt.Parse(data);

        Assert.NotNull(art);
        Assert.Equal("image/jpeg", art!.MimeType);
        Assert.True(art.HasImage);
    }

    [Fact]
    public void Parse_PngData_DetectsCorrectMime()
    {
        byte[] data = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A };
        var art = AlbumArt.Parse(data);

        Assert.NotNull(art);
        Assert.Equal("image/png", art!.MimeType);
    }

    [Fact]
    public void Parse_WithHeader_SkipsToJpeg()
    {
        byte[] data = { 0x00, 0x00, 0x00, 0x00, 0xFF, 0xD8, 0xFF, 0xE0 };
        var art = AlbumArt.Parse(data);

        Assert.NotNull(art);
        Assert.Equal("image/jpeg", art!.MimeType);
        Assert.Equal(4, art.ImageData.Length);
    }

    [Fact]
    public void Parse_NullOrTooShort_ReturnsNull()
    {
        Assert.Null(AlbumArt.Parse(null!));
        Assert.Null(AlbumArt.Parse(new byte[2]));
    }

    [Fact]
    public void Create_DirectConstruction_Works()
    {
        var art = AlbumArt.Create(new byte[] { 1, 2, 3 }, "image/png");
        Assert.Equal("image/png", art.MimeType);
        Assert.Equal(3, art.ImageData.Length);
        Assert.True(art.HasImage);
    }
}

public class SearchableItemTests
{
    [Fact]
    public void SearchableItem_Construction()
    {
        var item = new SearchableItem(42, "Test Label");
        Assert.Equal(42u, item.Id);
        Assert.Equal("Test Label", item.Label);
    }

    [Fact]
    public void ColorItem_Construction()
    {
        var item = new ColorItem(1, "Red", 0xFF0000);
        Assert.Equal(1u, item.Id);
        Assert.Equal("Red", item.Label);
        Assert.Equal(0xFF0000u, item.ColorCode);
    }

    [Fact]
    public void DataReference_FromCdjStatus()
    {
        var statusData = TestPacketBuilder.CreateCdjStatusPacket("CDJ", 2, 12000, 0x100000,
            rekordboxId: 456, trackSource: 0x03);
        var status = ProLink_NET.Models.CdjStatus.Parse(statusData);
        Assert.NotNull(status);

        var dataRef = DataReference.FromCdjStatus(status!);
        Assert.Equal(2, dataRef.PlayerNumber);
        Assert.Equal(ProLink_NET.Models.TrackSourceSlot.UsbSlot, dataRef.Slot);
        Assert.Equal(456u, dataRef.RekordboxId);
    }
}

