using System;
using System.Collections.Generic;
using System.Linq;
using ProLink_NET.DbServer;
using ProLink_NET.Util;

namespace ProLink_NET.Data
{
    /// <summary>
    /// キューポイントの種類。
    /// </summary>
    public enum CueType : byte
    {
        /// <summary>メモリーキュー</summary>
        MemoryCue = 0x00,

        /// <summary>ホットキュー</summary>
        HotCue = 0x01,

        /// <summary>ループ</summary>
        Loop = 0x02,
    }

    /// <summary>
    /// キューポイントの1エントリ。
    /// beat-link の CueList.Entry に対応。
    /// </summary>
    public class CueEntry
    {
        /// <summary>ホットキュー番号 (0 = メモリーキュー, 1-8 = ホットキュー)</summary>
        public byte HotCueNumber { get; set; }

        /// <summary>キュー種類</summary>
        public CueType Type { get; set; }

        /// <summary>キュー位置 (ミリ秒)</summary>
        public uint TimeMs { get; set; }

        /// <summary>ループ終了位置 (ミリ秒, ループの場合のみ有効)</summary>
        public uint LoopEndMs { get; set; }

        /// <summary>色 ID (0 = デフォルト)</summary>
        public byte ColorId { get; set; }

        /// <summary>コメント</summary>
        public string Comment { get; set; } = string.Empty;

        /// <summary>ループか否か</summary>
        public bool IsLoop => Type == CueType.Loop || LoopEndMs > TimeMs;

        public override string ToString()
        {
            string type;
            switch (Type)
            {
                case CueType.HotCue: type = $"HotCue#{HotCueNumber}"; break;
                case CueType.Loop: type = $"Loop#{HotCueNumber}"; break;
                default: type = "Memory"; break;
            }
            return $"CueEntry[{type} @{TimeMs}ms{(IsLoop ? $"-{LoopEndMs}ms" : "")}]";
        }
    }

    /// <summary>
    /// トラックのキューポイントリスト。
    /// beat-link の CueList.java に対応。
    /// </summary>
    public class CueList
    {
        /// <summary>キューエントリ配列</summary>
        public IReadOnlyList<CueEntry> Entries { get; }

        /// <summary>ホットキューのみ</summary>
        public IReadOnlyList<CueEntry> HotCues =>
            Entries.Where(e => e.Type == CueType.HotCue).ToList().AsReadOnly();

        /// <summary>メモリーキューのみ</summary>
        public IReadOnlyList<CueEntry> MemoryCues =>
            Entries.Where(e => e.Type == CueType.MemoryCue).ToList().AsReadOnly();

        /// <summary>ループのみ</summary>
        public IReadOnlyList<CueEntry> Loops =>
            Entries.Where(e => e.IsLoop).ToList().AsReadOnly();

        public CueList(IReadOnlyList<CueEntry> entries) { Entries = entries; }

        /// <summary>
        /// 指定ホットキュー番号のエントリを取得する。
        /// </summary>
        public CueEntry GetHotCue(int number)
        {
            return Entries.FirstOrDefault(e => e.Type == CueType.HotCue && e.HotCueNumber == number);
        }

        /// <summary>
        /// DB サーバーのメニューアイテム応答からパースする。
        /// </summary>
        public static CueList ParseFromMenuItems(IReadOnlyList<Message> menuItems)
        {
            if (menuItems == null || menuItems.Count == 0) return null;

            var entries = new List<CueEntry>();

            foreach (var item in menuItems)
            {
                if (item.Arguments.Count < 3) continue;

                var hotCueField = item.GetNumberArg(0);
                var typeField = item.GetNumberArg(1);
                var timeField = item.GetNumberArg(2);

                if (hotCueField == null || timeField == null) continue;

                var loopEndVal = item.Arguments.Count > 3 ? item.GetNumberArg(3) : null;
                var commentVal = item.Arguments.Count > 4 ? item.GetStringArg(4) : null;

                var entry = new CueEntry
                {
                    HotCueNumber = (byte)hotCueField.Value,
                    Type = typeField != null ? (CueType)(byte)typeField.Value : CueType.MemoryCue,
                    TimeMs = timeField.Value,
                    LoopEndMs = loopEndVal != null ? loopEndVal.Value : 0,
                    Comment = commentVal != null ? commentVal.Value : string.Empty,
                };

                entries.Add(entry);
            }

            return new CueList(entries);
        }

        /// <summary>
        /// バイナリデータから直接パースする。
        /// 
        /// エントリフォーマット (16 bytes each):
        ///   1 byte  : ホットキュー番号
        ///   1 byte  : キュータイプ
        ///   2 bytes : 予約
        ///   4 bytes : 位置 (ms)
        ///   4 bytes : ループ終了位置 (ms)
        ///   1 byte  : 色 ID
        ///   3 bytes : 予約
        /// </summary>
        public static CueList Parse(byte[] data)
        {
            if (data == null || data.Length < 16) return null;

            int headerSize = 0;
            if (data.Length > 0x18 + 16)
            {
                if (data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x00 && data[3] == 0x00)
                    headerSize = 0x18;
            }

            const int entrySize = 16;
            int dataLen = data.Length - headerSize;
            if (dataLen < entrySize) return null;

            int count = dataLen / entrySize;
            var entries = new List<CueEntry>();

            for (int i = 0; i < count; i++)
            {
                int offset = headerSize + (i * entrySize);
                if (offset + entrySize > data.Length) break;

                byte hotCue = data[offset];
                byte type = data[offset + 1];
                uint timeMs = PacketUtil.ReadUInt32BE(data, offset + 4);
                uint loopEnd = PacketUtil.ReadUInt32BE(data, offset + 8);
                byte colorId = data[offset + 12];

                if (timeMs == 0 && hotCue == 0 && type == 0) continue;

                entries.Add(new CueEntry
                {
                    HotCueNumber = hotCue,
                    Type = Enum.IsDefined(typeof(CueType), type) ? (CueType)type : CueType.MemoryCue,
                    TimeMs = timeMs,
                    LoopEndMs = loopEnd,
                    ColorId = colorId,
                });
            }

            return new CueList(entries);
        }

        /// <summary>直接構築 (テスト用)。</summary>
        public static CueList Create(params CueEntry[] entries)
        {
            return new CueList(entries);
        }

        public override string ToString()
        {
            return $"CueList[{Entries.Count} cues, {HotCues.Count} hot, {MemoryCues.Count} memory, {Loops.Count} loops]";
        }
    }
}

