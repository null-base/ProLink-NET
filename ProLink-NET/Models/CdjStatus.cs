using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models;

/// <summary>
/// CDJ/XDJ のステータスパケットを表すクラス。
/// beat-link の CdjStatus.java に対応。
/// ポート50002で受信するステータス情報を格納する。
/// パケットタイプ: 0x0A
/// </summary>
public class CdjStatus : DeviceUpdate
{
    /// <summary>ステータスパケットの最小サイズ</summary>
    public const int MinPacketSize = 0xCC;

    #region Play State Flags

    /// <summary>再生中か否か</summary>
    public bool IsPlaying { get; }

    /// <summary>マスターかどうか</summary>
    public bool IsTempoMaster { get; }

    /// <summary>同期 (Sync) が有効か</summary>
    public bool IsSynced { get; }

    /// <summary>On-Air (ミキサーのフェーダーが上がっている) か否か</summary>
    public bool IsOnAir { get; }

    /// <summary>ループ再生中か</summary>
    public bool IsLooping { get; }

    /// <summary>Cue 状態か (一時停止中にCueポイントにいる)</summary>
    public bool IsCued { get; }

    /// <summary>早送り/巻き戻し中か</summary>
    public bool IsSearching { get; }

    /// <summary>
    /// 一時停止中か (再生の逆)
    /// </summary>
    public bool IsPaused => !IsPlaying;

    /// <summary>
    /// 再生状態の詳細 enum 値。
    /// beat-link の F バイト (0x89) から解析。
    /// </summary>
    public PlayState PlayState { get; }

    #endregion

    #region Track Information

    /// <summary>ロードされているトラック番号</summary>
    public ushort TrackNumber { get; }

    /// <summary>rekordbox のトラック ID</summary>
    public uint RekordboxId { get; }

    /// <summary>トラックのソーススロット (USB, SD, rekordbox etc.)</summary>
    public TrackSourceSlot TrackSource { get; }

    /// <summary>トラックタイプ</summary>
    public TrackType TrackTypeValue { get; }

    #endregion

    #region Tempo / Pitch

    /// <summary>トラックの元BPM (100倍値)</summary>
    public ushort RawBpm { get; }

    /// <summary>トラックの元BPM</summary>
    public double Bpm => PacketUtil.RawBpmToDouble(RawBpm);

    /// <summary>ピッチ生値 (0x100000 = 通常速度)</summary>
    public uint Pitch { get; }

    /// <summary>ピッチ変化率 (1.0 = 通常速度)</summary>
    public double PitchMultiplier => PacketUtil.PitchToMultiplier(Pitch);

    /// <summary>実効BPM (BPM × ピッチ)</summary>
    public double EffectiveTempo => Bpm * PitchMultiplier;

    /// <summary>ピッチのパーセンテージ表示 (0% = 通常)</summary>
    public double PitchPercentage => PacketUtil.PitchToPercentage(Pitch);

    #endregion

    #region Beat / Position

    /// <summary>トラック内の現在ビート位置</summary>
    public uint BeatNumber { get; }

    /// <summary>小節内のビート位置 (1-4)</summary>
    public int BeatWithinBar { get; }

    /// <summary>トラック内の残り拍数</summary>
    public ushort BeatsUntilCue { get; }

    /// <summary>フェーダー位報告に使う値</summary>
    public byte PacketBytes_F => RawData.Length > 0x89 ? RawData[0x89] : (byte)0;

    #endregion

    #region 再生状態の詳細フラグ

    /// <summary>
    /// 再生状態フラグバイト (オフセット 0x89)。
    /// beat-link CdjStatus.java の F フィールド。
    /// </summary>
    public byte PlayState1 { get; }

    /// <summary>
    /// 追加の再生状態フラグ (オフセット 0x6E)。
    /// beat-link CdjStatus.java の P1 フィールド。
    /// </summary>
    public byte PlayState2 { get; }

    /// <summary>
    /// 追加の再生状態フラグ (オフセット 0x7E)。
    /// </summary>
    public byte PlayState3 { get; }

    #endregion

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

    /// <summary>
    /// ステータスパケット (ポート50002) をパースする。
    /// 
    /// beat-link CdjStatus.java に基づくオフセット:
    ///   0x0A      : パケットタイプ (0x0A)
    ///   0x0C-0x1F : デバイス名
    ///   0x21      : デバイス番号
    ///   0x27      : トラックタイプ/ソーススロット
    ///   0x28      : トラックタイプ
    ///   0x2C-0x2D : トラック番号
    ///   0x2C-0x2F : rekordbox ID  
    ///   0x6E      : PlayState (P1)
    ///   0x7E      : PlayState3  
    ///   0x89      : Play/Pause フラグ (F)
    ///   0x8B      : Firmware バイト (master indicator)
    ///   0x8E      : Sync フラグ
    ///   0x92-0x93 : BPM (100倍)
    ///   0x98-0x9B : ピッチ
    ///   0xA0      : Beat within bar
    ///   0xA4-0xA5 : Beats until cue
    ///   0xA6-0xA9 : Beat number
    /// </summary>
    public static CdjStatus? Parse(byte[] data, IPAddress? sourceAddress = null)
    {
        if (data.Length < MinPacketSize)
            return null;

        if (!PacketUtil.ValidateHeader(data))
            return null;

        // パケットタイプ 0x0A = CDJ Status
        byte packetType = data[0x0A];
        if (packetType != 0x0A)
            return null;

        string deviceName = PacketUtil.ReadDeviceName(data, 0x0C, 20);
        byte deviceNumber = data[0x21];

        // トラック情報
        var trackSource = (TrackSourceSlot)data[0x27];
        var trackType = (TrackType)data[0x28];
        ushort trackNumber = PacketUtil.ReadUInt16BE(data, 0x32);
        uint rekordboxId = PacketUtil.ReadUInt32BE(data, 0x2C);

        // 再生状態フラグ
        byte playState1 = data[0x6E]; // P1
        byte playState2 = data[0x7E]; // 追加フラグ
        byte flagByte = data[0x89];   // F (play/cue flag)

        // beat-link: isPlaying = Fが特定値
        // F = 0x04 or 0x06 or 0x09 -> NOT playing
        // F = 0x05 or 0x07 -> playing
        bool isPlaying = (flagByte & 0x01) != 0 && flagByte >= 0x04;

        // マスター状態: オフセット 0x8B
        bool isTempoMaster = data[0x8B] != 0;

        // Sync 状態: オフセット 0x8E
        bool isSynced = data[0x8E] != 0;

        // On-Air: オフセット 0x89 ビット
        bool isOnAir = (data[0x89] & 0x08) != 0;

        // ループ: P1 フラグの特定ビット
        bool isLooping = (playState1 & 0x04) != 0;

        // Cue 状態
        bool isCued = flagByte == 0x04 || flagByte == 0x06;

        // 検索中
        bool isSearching = flagByte == 0x09;

        // PlayState enum 解析
        PlayState playState = Enum.IsDefined(typeof(PlayState), flagByte)
            ? (PlayState)flagByte
            : PlayState.Unknown;

        // BPM とピッチ
        ushort rawBpm = PacketUtil.ReadUInt16BE(data, 0x92);
        uint rawPitch = PacketUtil.ReadUInt32BE(data, 0x98);

        // ビート情報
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

/// <summary>
/// トラックのソーススロット。
/// beat-link の CdjStatus.TrackSourceSlot に対応。
/// </summary>
public enum TrackSourceSlot : byte
{
    Unknown = 0x00,
    CdSlot = 0x01,
    SdSlot = 0x02,
    UsbSlot = 0x03,
    Collection = 0x04,  // rekordbox collection
}

/// <summary>
/// トラックのタイプ。
/// </summary>
public enum TrackType : byte
{
    Unknown = 0x00,
    Rekordbox = 0x01,
    Cd = 0x05,
}

