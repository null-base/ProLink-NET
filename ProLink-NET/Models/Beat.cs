using System.Net;
using ProLink_NET.Util;

namespace ProLink_NET.Models;

/// <summary>
/// ビートパケットを表すクラス。
/// beat-link の Beat.java に対応。
/// ポート50001で受信するビート情報を格納する。
/// </summary>
public class Beat : DeviceUpdate
{
    /// <summary>
    /// beat-link ではビートパケットの最小サイズは 0x60 バイト。
    /// </summary>
    public const int MinPacketSize = 0x60;

    /// <summary>BPM (例: 128.50)</summary>
    public double Bpm { get; }

    /// <summary>
    /// ピッチ (生値)。0x100000 が通常速度(100%)。
    /// </summary>
    public uint Pitch { get; }

    /// <summary>
    /// 実効テンポ (BPM × ピッチ)。
    /// </summary>
    public double EffectiveTempo { get; }

    /// <summary>
    /// ビート番号 (小節内の位置: 1-4)。
    /// beat-link の Beat.getBeatWithinBar() に対応。
    /// </summary>
    public int BeatWithinBar { get; }

    /// <summary>
    /// トラック内の累積ビート番号。
    /// </summary>
    public long BeatNumber { get; }

    /// <summary>
    /// テンポマスターか否か。
    /// </summary>
    public bool IsMaster { get; }

    private Beat(byte[] rawData, string deviceName, byte deviceNumber, IPAddress address,
        double bpm, uint pitch, double effectiveTempo, int beatWithinBar, long beatNumber, bool isMaster)
        : base(rawData, deviceName, deviceNumber, address)
    {
        Bpm = bpm;
        Pitch = pitch;
        EffectiveTempo = effectiveTempo;
        BeatWithinBar = beatWithinBar;
        BeatNumber = beatNumber;
        IsMaster = isMaster;
    }

    /// <summary>
    /// 生のUDPパケットデータからBeatオブジェクトを解析する。
    /// beat-link のオフセットに準拠:
    ///   0x0A      : パケットタイプ (0x28 = beat)
    ///   0x0B-0x1F : デバイス名
    ///   0x21      : デバイス番号
    ///   0x5C-0x5D : BPM (100倍整数)
    ///   0x54-0x57 : ピッチ (32bit)
    ///   0x5E      : Beat within bar (1-4)
    ///   0x24-0x27 : 次のビートまでのmsec (bar beat 1)
    ///   0x28-0x2B : 次のビートまでのmsec (bar beat 2)
    ///   0x2C-0x2F : 次のビートまでのmsec (bar beat 3)
    ///   0x30-0x33 : 次のビートまでのmsec (bar beat 4)
    /// </summary>
    public static Beat? Parse(byte[] data, IPAddress? sourceAddress = null)
    {
        if (data.Length < MinPacketSize)
            return null;

        // ヘッダ検証
        if (!PacketUtil.ValidateHeader(data))
            return null;

        // パケットタイプチェック: 0x28 = beat
        byte packetType = data[0x0A];
        if (packetType != 0x28)
            return null;

        string deviceName = PacketUtil.ReadDeviceName(data, 0x0B, 20);
        byte deviceNumber = data[0x21];

        // BPM: オフセット 0x5A-0x5B (beat-link の Beat.java: getBpm())
        ushort rawBpm = PacketUtil.ReadUInt16BE(data, 0x5A);
        double bpm = PacketUtil.RawBpmToDouble(rawBpm);

        // ピッチ: オフセット 0x54-0x57
        uint rawPitch = PacketUtil.ReadUInt32BE(data, 0x54);
        double pitchMultiplier = PacketUtil.PitchToMultiplier(rawPitch);
        double effectiveTempo = bpm * pitchMultiplier;

        // Beat within bar: オフセット 0x5C
        int beatWithinBar = data[0x5C];
        if (beatWithinBar < 1 || beatWithinBar > 4)
            beatWithinBar = 0; // 不明な場合

        // 累積ビート番号: ミキサーの場合は無い場合がある
        long beatNumber = 0;

        // マスター状態: デバイスナンバーフィールドの近辺でフラグ判定
        // beat-link ではビートパケットの 0x9F が DeviceMasterIsPlaying
        bool isMaster = false;
        if (data.Length > 0x9F)
        {
            isMaster = data[0x9F] != 0;
        }

        return new Beat(
            data, deviceName, deviceNumber, sourceAddress ?? IPAddress.None,
            bpm, rawPitch, effectiveTempo, beatWithinBar, beatNumber, isMaster);
    }

    public override string ToString()
    {
        return $"Beat[{DeviceName} #{DeviceNumber} BPM:{Bpm:F2} Pitch:{PacketUtil.PitchToPercentage(Pitch):+0.00;-0.00}% " +
               $"BeatInBar:{BeatWithinBar} Master:{IsMaster}]";
    }
}

