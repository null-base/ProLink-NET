﻿using System.Buffers.Binary;
using System.Net;
using System.Text;

namespace ProLink_NET.Util;

/// <summary>
/// Pro DJ Link パケットの解析・構築に使うユーティリティメソッド群。
/// beat-link の Util.java に対応。
/// </summary>
public static class PacketUtil
{
    /// <summary>
    /// Pro DJ Link パケットの共通マジックヘッダ (10 bytes)。
    /// "Qspt1WmJOL" = 0x51 0x73 0x70 0x74 0x31 0x57 0x6D 0x4A 0x4F 0x4C
    /// オフセット 0x0A はパケットタイプバイトとなる。
    /// </summary>
    public static readonly byte[] ProLinkHeader = { 0x51, 0x73, 0x70, 0x74, 0x31, 0x57, 0x6D, 0x4A, 0x4F, 0x4C };

    /// <summary>
    /// パケットが Pro DJ Link プロトコルのヘッダで始まるかを検証する。
    /// </summary>
    public static bool ValidateHeader(ReadOnlySpan<byte> data)
    {
        if (data.Length < ProLinkHeader.Length)
            return false;

        return data[..ProLinkHeader.Length].SequenceEqual(ProLinkHeader);
    }

    /// <summary>
    /// パケットのタイプバイト (オフセット 0x0A) を取得する。
    /// </summary>
    public static byte GetPacketType(ReadOnlySpan<byte> data)
    {
        if (data.Length <= 0x0A)
            return 0;
        return data[0x0A];
    }

    /// <summary>
    /// パケットからデバイス名を読み取る (オフセット 0x0C から 最大20バイト)。
    /// beat-link では名前の開始オフセットはパケットタイプにより異なる。
    /// </summary>
    public static string ReadDeviceName(ReadOnlySpan<byte> data, int offset, int maxLength = 20)
    {
        if (data.Length < offset + maxLength)
            maxLength = data.Length - offset;
        if (maxLength <= 0) return string.Empty;

        var nameSpan = data.Slice(offset, maxLength);
        int nullIndex = nameSpan.IndexOf((byte)0);
        if (nullIndex >= 0)
            nameSpan = nameSpan[..nullIndex];

        return Encoding.ASCII.GetString(nameSpan);
    }

    /// <summary>
    /// BigEndian の 2 バイト符号なし整数を読み取る。
    /// </summary>
    public static ushort ReadUInt16BE(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
    }

    /// <summary>
    /// BigEndian の 4 バイト符号なし整数を読み取る。
    /// </summary>
    public static uint ReadUInt32BE(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
    }

    /// <summary>
    /// BigEndian の 4 バイト符号付き整数を読み取る。
    /// </summary>
    public static int ReadInt32BE(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadInt32BigEndian(data.Slice(offset, 4));
    }

    /// <summary>
    /// ピッチ値(32bit)を実際のパーセンテージに変換する。
    /// beat-link ではピッチは 0x100000 を基準 (100%) として格納される。
    /// 返り値は 1.0 = 通常速度、0.92 = -8%、1.08 = +8% 等。
    /// </summary>
    public static double PitchToMultiplier(uint rawPitch)
    {
        return rawPitch / (double)0x100000;
    }

    /// <summary>
    /// ピッチ値を ±% 表示用に変換。 0% = 通常速度。
    /// </summary>
    public static double PitchToPercentage(uint rawPitch)
    {
        return (PitchToMultiplier(rawPitch) - 1.0) * 100.0;
    }

    /// <summary>
    /// BPM値(生の整数)を実際のBPMに変換する。
    /// beat-link では BPM は100倍された整数で格納される。
    /// </summary>
    public static double RawBpmToDouble(ushort rawBpm)
    {
        return rawBpm / 100.0;
    }

    /// <summary>
    /// 4バイトのMACアドレスの一部またはIPアドレスを読み取る。
    /// </summary>
    public static IPAddress ReadIPAddress(ReadOnlySpan<byte> data, int offset)
    {
        if (data.Length < offset + 4)
            return IPAddress.None;
        return new IPAddress(data.Slice(offset, 4));
    }

    /// <summary>
    /// MACアドレスを6バイトから読み取る。
    /// </summary>
    public static byte[] ReadMacAddress(ReadOnlySpan<byte> data, int offset)
    {
        if (data.Length < offset + 6)
            return new byte[6];
        return data.Slice(offset, 6).ToArray();
    }

    /// <summary>
    /// MACアドレスを文字列表現に変換する。
    /// </summary>
    public static string FormatMacAddress(byte[] mac)
    {
        if (mac == null || mac.Length != 6)
            return "??:??:??:??:??:??";
        return string.Join(":", mac.Select(b => b.ToString("X2")));
    }

    /// <summary>
    /// BigEndian で 2 バイト値を書き込む。
    /// </summary>
    public static void WriteUInt16BE(Span<byte> data, int offset, ushort value)
    {
        BinaryPrimitives.WriteUInt16BigEndian(data.Slice(offset, 2), value);
    }

    /// <summary>
    /// BigEndian で 4 バイト値を書き込む。
    /// </summary>
    public static void WriteUInt32BE(Span<byte> data, int offset, uint value)
    {
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), value);
    }

    /// <summary>
    /// パケットヘッダを書き込む (先頭11バイト)。
    /// </summary>
    public static void WriteHeader(Span<byte> data)
    {
        ProLinkHeader.AsSpan().CopyTo(data);
    }

    /// <summary>
    /// デバイス名を ASCII でパケットに書き込む。
    /// </summary>
    public static void WriteDeviceName(Span<byte> data, int offset, string name, int maxLength = 20)
    {
        var nameBytes = Encoding.ASCII.GetBytes(name);
        var len = Math.Min(nameBytes.Length, maxLength);
        nameBytes.AsSpan(0, len).CopyTo(data.Slice(offset, maxLength));
    }
}

