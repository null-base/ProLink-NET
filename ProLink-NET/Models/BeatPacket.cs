using System.Buffers.Binary;

namespace ProLink_NET.Models;

/// <summary>
/// [互換レイヤー] 旧 BeatPacket 構造体。
/// 新しいコードでは <see cref="Beat"/> クラスを使用してください。
/// </summary>
[Obsolete("Use Beat class instead.")]
public struct BeatPacket
{
    public byte DeviceNumber { get; init; }
    public float Bpm { get; init; }
    public int BeatNumber { get; init; }
    public bool IsMaster { get; init; }

    /// <summary>
    /// Beat オブジェクトから BeatPacket を作成する (互換用)。
    /// </summary>
    public static BeatPacket FromBeat(Beat beat)
    {
        return new BeatPacket
        {
            DeviceNumber = beat.DeviceNumber,
            Bpm = (float)beat.Bpm,
            BeatNumber = beat.BeatWithinBar,
            IsMaster = beat.IsMaster,
        };
    }
}

