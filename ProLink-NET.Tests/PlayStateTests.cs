using ProLink_NET.Models;

namespace ProLink_NET.Tests;

public class PlayStateTests
{
    [Theory]
    [InlineData(PlayState.Playing, true)]
    [InlineData(PlayState.Looping, true)]
    [InlineData(PlayState.CuePlaying, true)]
    [InlineData(PlayState.CueScratch, true)]
    [InlineData(PlayState.Paused, false)]
    [InlineData(PlayState.Stopped, false)]
    [InlineData(PlayState.Cued, false)]
    [InlineData(PlayState.NoTrack, false)]
    [InlineData(PlayState.Searching, false)]
    [InlineData(PlayState.SpunDown, false)]
    [InlineData(PlayState.Ended, false)]
    [InlineData(PlayState.Unknown, false)]
    public void IsActuallyPlaying_ReturnsExpected(PlayState state, bool expected)
    {
        Assert.Equal(expected, state.IsActuallyPlaying());
    }

    [Theory]
    [InlineData(PlayState.NoTrack, true)]
    [InlineData(PlayState.Stopped, true)]
    [InlineData(PlayState.Paused, true)]
    [InlineData(PlayState.Cued, true)]
    [InlineData(PlayState.SpunDown, true)]
    [InlineData(PlayState.Ended, true)]
    [InlineData(PlayState.Playing, false)]
    [InlineData(PlayState.Looping, false)]
    [InlineData(PlayState.CuePlaying, false)]
    [InlineData(PlayState.CueScratch, false)]
    [InlineData(PlayState.Searching, false)]
    [InlineData(PlayState.Unknown, false)]
    public void IsStopped_ReturnsExpected(PlayState state, bool expected)
    {
        Assert.Equal(expected, state.IsStopped());
    }
}

