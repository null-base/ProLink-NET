namespace ProLink_NET.Data
{
    /// <summary>
    /// 検索可能なアイテム (アーティスト、アルバム、ジャンル等)。
    /// beat-link の SearchableItem.java に対応。
    /// </summary>
    public class SearchableItem
    {
        /// <summary>rekordbox 内部 ID</summary>
        public uint Id { get; set; }

        /// <summary>表示ラベル</summary>
        public string Label { get; set; } = string.Empty;

        public SearchableItem() { }
        public SearchableItem(uint id, string label) { Id = id; Label = label ?? string.Empty; }

        public override string ToString() => $"{Label} (ID:{Id})";
    }

    /// <summary>
    /// DJ が割り当てた色タグ。
    /// beat-link の ColorItem.java に対応。
    /// </summary>
    public class ColorItem
    {
        /// <summary>色 ID</summary>
        public uint Id { get; set; }

        /// <summary>色名ラベル</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>色コード (RGB)</summary>
        public uint ColorCode { get; set; }

        public ColorItem() { }
        public ColorItem(uint id, string label, uint colorCode) { Id = id; Label = label ?? string.Empty; ColorCode = colorCode; }

        public override string ToString() => $"{Label} (0x{ColorCode:X6})";
    }
}
