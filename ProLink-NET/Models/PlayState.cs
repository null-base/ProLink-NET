namespace ProLink_NET.Models
{
    /// <summary>
    /// CDJ の再生状態を表す列挙型。
    /// </summary>
    public enum PlayState : byte
    {
        Unknown = 0x00,
        NoTrack = 0x01,
        Stopped = 0x02,
        Playing = 0x03,
        Looping = 0x04,
        Paused = 0x05,
        Cued = 0x06,
        CuePlaying = 0x07,
        CueScratch = 0x08,
        Searching = 0x09,
        SpunDown = 0x0E,
        Ended = 0x11,
    }

    /// <summary>
    /// PlayState に関するユーティリティ拡張メソッド。
    /// </summary>
    public static class PlayStateExtensions
    {
        /// <summary>実際に音声を再生しているか</summary>
        public static bool IsActuallyPlaying(this PlayState state)
        {
            switch (state)
            {
                case PlayState.Playing:
                case PlayState.Looping:
                case PlayState.CuePlaying:
                case PlayState.CueScratch:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>一時停止または停止しているか</summary>
        public static bool IsStopped(this PlayState state)
        {
            switch (state)
            {
                case PlayState.NoTrack:
                case PlayState.Stopped:
                case PlayState.Paused:
                case PlayState.Cued:
                case PlayState.SpunDown:
                case PlayState.Ended:
                    return true;
                default:
                    return false;
            }
        }
    }
}
