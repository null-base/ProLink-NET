namespace ProLink_NET.Models;

/// <summary>
/// CDJ の再生状態を表す列挙型。
/// beat-link CdjStatus.java の PlayState1 (F バイト、オフセット 0x89) の解釈に対応。
/// </summary>
public enum PlayState : byte
{
    /// <summary>不明 / 未定義</summary>
    Unknown = 0x00,

    /// <summary>トラック未ロード</summary>
    NoTrack = 0x01,

    /// <summary>停止中 (トラックロード済みだが再生していない)</summary>
    Stopped = 0x02,

    /// <summary>通常再生中</summary>
    Playing = 0x03,

    /// <summary>ループ再生中</summary>
    Looping = 0x04,

    /// <summary>一時停止中</summary>
    Paused = 0x05,

    /// <summary>Cue 待ち (Cue ポイントで一時停止)</summary>
    Cued = 0x06,

    /// <summary>Cue プレイ (Cue ボタン押下中の再生)</summary>
    CuePlaying = 0x07,

    /// <summary>Cue スクラッチ</summary>
    CueScratch = 0x08,

    /// <summary>探索中 (早送り/巻き戻し)</summary>
    Searching = 0x09,

    /// <summary>スピンダウン中 (再生停止アニメーション)</summary>
    SpunDown = 0x0E,

    /// <summary>終了 (トラック末尾に到達)</summary>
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
        return state switch
        {
            PlayState.Playing => true,
            PlayState.Looping => true,
            PlayState.CuePlaying => true,
            PlayState.CueScratch => true,
            _ => false,
        };
    }

    /// <summary>一時停止または停止しているか</summary>
    public static bool IsStopped(this PlayState state)
    {
        return state switch
        {
            PlayState.NoTrack => true,
            PlayState.Stopped => true,
            PlayState.Paused => true,
            PlayState.Cued => true,
            PlayState.SpunDown => true,
            PlayState.Ended => true,
            _ => false,
        };
    }
}

