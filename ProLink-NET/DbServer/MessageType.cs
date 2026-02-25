namespace ProLink_NET.DbServer
{
    /// <summary>
    /// DB サーバーメッセージタイプ。
    /// beat-link の Message.KnownType に対応。
    /// </summary>
    public enum MessageType : ushort
    {
        /// <summary>セットアップ要求 (接続直後のハンドシェイク)</summary>
        Setup = 0x0000,

        /// <summary>メニューヘッダ要求</summary>
        MenuHeader = 0x4000,

        /// <summary>メニューアイテム要求</summary>
        MenuItem = 0x4001,

        /// <summary>メニューフッタ要求</summary>
        MenuFooter = 0x4002,

        /// <summary>レンダリング要求 (メニュー表示)</summary>
        RenderMenuRequest = 0x3000,

        /// <summary>メタデータ要求</summary>
        MetadataRequest = 0x2002,

        /// <summary>アルバムアート要求</summary>
        AlbumArtRequest = 0x2003,

        /// <summary>波形プレビュー要求</summary>
        WaveformPreviewRequest = 0x2004,

        /// <summary>ビートグリッド要求</summary>
        BeatGridRequest = 0x2104,

        /// <summary>キューポイント要求</summary>
        CuePointsRequest = 0x2104,

        /// <summary>波形詳細要求</summary>
        WaveformDetailRequest = 0x2204,

        /// <summary>成功応答</summary>
        Success = 0x4000,

        /// <summary>メニューが利用可能</summary>
        MenuAvailable = 0x4003,

        /// <summary>不明/汎用</summary>
        Unknown = 0xFFFF,
    }
}
