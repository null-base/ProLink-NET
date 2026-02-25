using System;
using System.Collections.Generic;
using ProLink_NET.Util;

namespace ProLink_NET.Data
{
    /// <summary>
    /// ビートグリッドの1エントリ。
    /// beat-link の BeatGrid.BeatGridEntry に対応。
    /// </summary>
    public struct BeatGridEntry
    {
        /// <summary>ビート番号 (1-based)</summary>
        public int BeatNumber { get; set; }

        /// <summary>トラック内の時間位置 (ミリ秒)</summary>
        public uint TimeMs { get; set; }

        /// <summary>テンポ (BPM × 100)</summary>
        public ushort Tempo { get; set; }

        /// <summary>BPM (実数)</summary>
        public double Bpm => Tempo / 100.0;

        /// <summary>小節内のビート位置 (1-4)</summary>
        public int BeatWithinBar => ((BeatNumber - 1) % 4) + 1;
    }

    /// <summary>
    /// トラックのビートグリッド。
    /// beat-link の BeatGrid.java に対応。
    /// CDJ がトラック解析時に生成するビートタイミング情報。
    /// </summary>
    public class BeatGrid
    {
        /// <summary>ビートグリッドエントリ配列</summary>
        public IReadOnlyList<BeatGridEntry> Entries { get; }

        /// <summary>ビート数</summary>
        public int BeatCount => Entries.Count;

        public BeatGrid(IReadOnlyList<BeatGridEntry> entries) { Entries = entries; }

        /// <summary>
        /// 指定時間(ms)における、またはその直前のビートエントリを取得する。
        /// </summary>
        public BeatGridEntry? FindBeatAtTime(double timeMs)
        {
            if (Entries.Count == 0) return null;

            // バイナリサーチ
            int lo = 0, hi = Entries.Count - 1;
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (Entries[mid].TimeMs <= timeMs) lo = mid + 1;
                else hi = mid - 1;
            }

            return hi >= 0 ? Entries[hi] : Entries[0];
        }

        /// <summary>
        /// 指定ビート番号のエントリを取得する。
        /// </summary>
        public BeatGridEntry? GetBeat(int beatNumber)
        {
            if (beatNumber < 1 || beatNumber > Entries.Count) return null;
            return Entries[beatNumber - 1];
        }

        /// <summary>
        /// 指定時間(ms)での BPM を取得する。
        /// </summary>
        public double? GetBpmAtTime(double timeMs)
        {
            var beat = FindBeatAtTime(timeMs);
            if (beat.HasValue) return beat.Value.Bpm;
            return null;
        }

        /// <summary>
        /// バイナリデータからビートグリッドをパースする。
        /// 
        /// beat-link のフォーマット:
        /// - 先頭に固定ヘッダ (beat-link では検証のみ)
        /// - 各エントリ: 2 bytes BeatNumber + 2 bytes Tempo + 4 bytes TimeMs
        ///   (エントリサイズ = 8 bytes)
        /// 
        /// 実際のフォーマットでは先頭にヘッダがある場合がある。
        /// </summary>
        public static BeatGrid Parse(byte[] data)
        {
            if (data == null || data.Length < 8) return null;

            // ヘッダスキップ: beat-link では最初の数バイトを検証してスキップ
            // 一般的なヘッダサイズ = 0x14 (20バイト)
            // ヘッダの特徴: 先頭4バイトがマジック値 0x00 で、かつ十分なデータ量がある
            int headerSize = 0;
            if (data.Length > 0x14 + 8) // ヘッダ + 少なくとも1エントリ
            {
                // ヘッダの存在をチェック
                // beat-link の BeatGrid ヘッダは先頭が 0x00 で始まる
                if (data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x00 && data[3] == 0x00)
                    headerSize = 0x14;
            }

            const int entrySize = 8;
            int dataLength = data.Length - headerSize;
            if (dataLength < entrySize) return null;

            int entryCount = dataLength / entrySize;
            var entries = new BeatGridEntry[entryCount];

            for (int i = 0; i < entryCount; i++)
            {
                int offset = headerSize + (i * entrySize);
                if (offset + entrySize > data.Length) break;

                ushort beatNum = PacketUtil.ReadUInt16BE(data, offset);
                ushort tempo = PacketUtil.ReadUInt16BE(data, offset + 2);
                uint timeMs = PacketUtil.ReadUInt32BE(data, offset + 4);

                entries[i] = new BeatGridEntry
                {
                    BeatNumber = beatNum == 0 ? i + 1 : beatNum,
                    Tempo = tempo,
                    TimeMs = timeMs,
                };
            }

            return new BeatGrid(entries);
        }

        /// <summary>
        /// エントリリストから直接構築する (テスト用)。
        /// </summary>
        public static BeatGrid Create(params BeatGridEntry[] entries)
        {
            return new BeatGrid(entries);
        }

        public override string ToString()
        {
            if (Entries.Count == 0) return "BeatGrid[empty]";
            return $"BeatGrid[{BeatCount} beats, {Entries[0].Bpm:F1}-{Entries[Entries.Count - 1].Bpm:F1} BPM]";
        }
    }
}
