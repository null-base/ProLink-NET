namespace ProLink_NET.Data;

/// <summary>
/// 検索可能なアイテム (アーティスト、アルバム、ジャンル等)。
/// beat-link の SearchableItem.java に対応。
/// </summary>
public record SearchableItem
{
    /// <summary>rekordbox 内部 ID</summary>
    public uint Id { get; init; }

    /// <summary>表示ラベル</summary>
    public string Label { get; init; } = string.Empty;

    public SearchableItem() { }
    public SearchableItem(uint id, string label)
    {
        Id = id;
        Label = label;
    }

    public override string ToString() => $"{Label} (ID:{Id})";
}

/// <summary>
/// DJ が割り当てた色タグ。
/// beat-link の ColorItem.java に対応。
/// </summary>
public record ColorItem
{
    /// <summary>色 ID</summary>
    public uint Id { get; init; }

    /// <summary>色名ラベル</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>色コード (RGB)</summary>
    public uint ColorCode { get; init; }

    public ColorItem() { }
    public ColorItem(uint id, string label, uint colorCode)
    {
        Id = id;
        Label = label;
        ColorCode = colorCode;
    }

    public override string ToString() => $"{Label} (0x{ColorCode:X6})";
}

