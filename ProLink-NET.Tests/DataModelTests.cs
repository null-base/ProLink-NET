using System.Buffers.Binary;
using ProLink_NET.Data;

namespace ProLink_NET.Tests;

public class BeatGridTests
{
    [Fact]
    public void Create_ManualEntries_Works()
    {
        var grid = BeatGrid.Create(
            new BeatGridEntry { BeatNumber = 1, TimeMs = 0, Tempo = 12800 },
            new BeatGridEntry { BeatNumber = 2, TimeMs = 469, Tempo = 12800 },
            new BeatGridEntry { BeatNumber = 3, TimeMs = 938, Tempo = 12800 },
            new BeatGridEntry { BeatNumber = 4, TimeMs = 1406, Tempo = 12800 });

        Assert.Equal(4, grid.BeatCount);
        Assert.Equal(128.0, grid.Entries[0].Bpm, 1);
    }

    [Fact]
    public void GetBeat_ValidIndex_ReturnsEntry()
    {
        var grid = BeatGrid.Create(
            new BeatGridEntry { BeatNumber = 1, TimeMs = 0, Tempo = 12000 },
            new BeatGridEntry { BeatNumber = 2, TimeMs = 500, Tempo = 12000 });

        var beat = grid.GetBeat(1);
        Assert.NotNull(beat);
        Assert.Equal(0u, beat!.Value.TimeMs);

        beat = grid.GetBeat(2);
        Assert.NotNull(beat);
        Assert.Equal(500u, beat!.Value.TimeMs);
    }

    [Fact]
    public void GetBeat_InvalidIndex_ReturnsNull()
    {
        var grid = BeatGrid.Create(
            new BeatGridEntry { BeatNumber = 1, TimeMs = 0, Tempo = 12000 });

        Assert.Null(grid.GetBeat(0));
        Assert.Null(grid.GetBeat(5));
    }

    [Fact]
    public void FindBeatAtTime_FindsCorrectBeat()
    {
        var grid = BeatGrid.Create(
            new BeatGridEntry { BeatNumber = 1, TimeMs = 0, Tempo = 12000 },
            new BeatGridEntry { BeatNumber = 2, TimeMs = 500, Tempo = 12000 },
            new BeatGridEntry { BeatNumber = 3, TimeMs = 1000, Tempo = 12000 },
            new BeatGridEntry { BeatNumber = 4, TimeMs = 1500, Tempo = 12000 });

        var beat = grid.FindBeatAtTime(750);
        Assert.NotNull(beat);
        Assert.Equal(2, beat!.Value.BeatNumber); // 500ms ≤ 750 < 1000ms

        beat = grid.FindBeatAtTime(0);
        Assert.Equal(1, beat!.Value.BeatNumber);

        beat = grid.FindBeatAtTime(1500);
        Assert.Equal(4, beat!.Value.BeatNumber);

        beat = grid.FindBeatAtTime(9999);
        Assert.Equal(4, beat!.Value.BeatNumber); // beyond last
    }

    [Fact]
    public void FindBeatAtTime_EmptyGrid_ReturnsNull()
    {
        var grid = BeatGrid.Create();
        Assert.Null(grid.FindBeatAtTime(100));
    }

    [Fact]
    public void GetBpmAtTime_ReturnsCorrectBpm()
    {
        var grid = BeatGrid.Create(
            new BeatGridEntry { BeatNumber = 1, TimeMs = 0, Tempo = 12000 },
            new BeatGridEntry { BeatNumber = 2, TimeMs = 500, Tempo = 13000 });

        Assert.Equal(120.0, grid.GetBpmAtTime(0)!.Value, 1);
        Assert.Equal(130.0, grid.GetBpmAtTime(600)!.Value, 1);
    }

    [Fact]
    public void BeatWithinBar_Calculates_Correctly()
    {
        Assert.Equal(1, new BeatGridEntry { BeatNumber = 1 }.BeatWithinBar);
        Assert.Equal(2, new BeatGridEntry { BeatNumber = 2 }.BeatWithinBar);
        Assert.Equal(3, new BeatGridEntry { BeatNumber = 3 }.BeatWithinBar);
        Assert.Equal(4, new BeatGridEntry { BeatNumber = 4 }.BeatWithinBar);
        Assert.Equal(1, new BeatGridEntry { BeatNumber = 5 }.BeatWithinBar);
        Assert.Equal(2, new BeatGridEntry { BeatNumber = 6 }.BeatWithinBar);
    }

    [Fact]
    public void Parse_BinaryData_Works()
    {
        // Create binary data: 4 entries, no header (raw entries)
        var data = new byte[32]; // 4 entries × 8 bytes
        // Entry 1: beatNum=1, tempo=12800, timeMs=0
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(0), 1);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(2), 12800);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), 0);
        // Entry 2: beatNum=2, tempo=12800, timeMs=469
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(8), 2);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(10), 12800);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12), 469);
        // Entry 3: beatNum=3, tempo=12800, timeMs=938
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(16), 3);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(18), 12800);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(20), 938);
        // Entry 4: beatNum=4, tempo=12800, timeMs=1406
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(24), 4);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(26), 12800);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(28), 1406);

        var grid = BeatGrid.Parse(data);

        Assert.NotNull(grid);
        Assert.Equal(4, grid!.BeatCount);
        Assert.Equal(128.0, grid.Entries[0].Bpm, 1);
        Assert.Equal(469u, grid.Entries[1].TimeMs);
    }

    [Fact]
    public void Parse_NullOrTooShort_ReturnsNull()
    {
        Assert.Null(BeatGrid.Parse(null!));
        Assert.Null(BeatGrid.Parse(new byte[4]));
    }
}

public class CueListTests
{
    [Fact]
    public void Create_ManualEntries_Works()
    {
        var cueList = CueList.Create(
            new CueEntry { HotCueNumber = 1, Type = CueType.HotCue, TimeMs = 5000 },
            new CueEntry { HotCueNumber = 2, Type = CueType.HotCue, TimeMs = 30000 },
            new CueEntry { HotCueNumber = 0, Type = CueType.MemoryCue, TimeMs = 1000 },
            new CueEntry { HotCueNumber = 3, Type = CueType.Loop, TimeMs = 60000, LoopEndMs = 68000 });

        Assert.Equal(4, cueList.Entries.Count);
        Assert.Equal(2, cueList.HotCues.Count);
        Assert.Single(cueList.MemoryCues);
        Assert.Single(cueList.Loops);
    }

    [Fact]
    public void GetHotCue_FindsCorrectCue()
    {
        var cueList = CueList.Create(
            new CueEntry { HotCueNumber = 1, Type = CueType.HotCue, TimeMs = 5000 },
            new CueEntry { HotCueNumber = 2, Type = CueType.HotCue, TimeMs = 30000 });

        var cue = cueList.GetHotCue(2);
        Assert.NotNull(cue);
        Assert.Equal(30000u, cue!.TimeMs);
    }

    [Fact]
    public void GetHotCue_NotFound_ReturnsNull()
    {
        var cueList = CueList.Create(
            new CueEntry { HotCueNumber = 1, Type = CueType.HotCue, TimeMs = 5000 });

        Assert.Null(cueList.GetHotCue(8));
    }

    [Fact]
    public void CueEntry_IsLoop_True_WhenLoopType()
    {
        var entry = new CueEntry { Type = CueType.Loop, TimeMs = 1000, LoopEndMs = 2000 };
        Assert.True(entry.IsLoop);
    }

    [Fact]
    public void CueEntry_IsLoop_True_WhenLoopEndGreaterThanTime()
    {
        var entry = new CueEntry { Type = CueType.HotCue, TimeMs = 1000, LoopEndMs = 2000 };
        Assert.True(entry.IsLoop);
    }

    [Fact]
    public void CueEntry_IsLoop_False_WhenNotLoop()
    {
        var entry = new CueEntry { Type = CueType.HotCue, TimeMs = 1000, LoopEndMs = 0 };
        Assert.False(entry.IsLoop);
    }

    [Fact]
    public void Parse_BinaryData_Works()
    {
        // Create binary data: 2 entries × 16 bytes, no header
        var data = new byte[32];
        // Entry 1: HotCue #1, type=HotCue(1), time=5000ms
        data[0] = 1;  // hotcue
        data[1] = 1;  // type = HotCue
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), 5000);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), 0);
        data[12] = 0;  // colorId

        // Entry 2: HotCue #2, type=HotCue(1), time=30000ms
        data[16] = 2;
        data[17] = 1;
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(20), 30000);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(24), 0);

        var cueList = CueList.Parse(data);

        Assert.NotNull(cueList);
        Assert.Equal(2, cueList!.Entries.Count);
        Assert.Equal(5000u, cueList.Entries[0].TimeMs);
        Assert.Equal(30000u, cueList.Entries[1].TimeMs);
    }

    [Fact]
    public void Parse_NullOrTooShort_ReturnsNull()
    {
        Assert.Null(CueList.Parse(null!));
        Assert.Null(CueList.Parse(new byte[4]));
    }
}

