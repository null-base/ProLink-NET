using System.Collections.Generic;
using ProLink_NET.DbServer;

namespace ProLink_NET.Data
{
    /// <summary>
    /// トラックメタデータ。
    /// beat-link の TrackMetadata.java に対応。
    /// DB サーバーからのレスポンスをパースして構築する。
    /// </summary>
    public class TrackMetadata
    {
        /// <summary>rekordbox ID</summary>
        public uint RekordboxId { get; set; }

        /// <summary>トラックタイトル</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>アーティスト</summary>
        public SearchableItem Artist { get; set; }

        /// <summary>アルバム</summary>
        public SearchableItem Album { get; set; }

        /// <summary>ジャンル</summary>
        public SearchableItem Genre { get; set; }

        /// <summary>レーベル</summary>
        public SearchableItem Label { get; set; }

        /// <summary>トラック長 (秒)</summary>
        public ushort Duration { get; set; }

        /// <summary>BPM (100倍値)</summary>
        public ushort Bpm { get; set; }

        /// <summary>BPM (実数)</summary>
        public double BpmValue => Bpm / 100.0;

        /// <summary>レーティング (0-5)</summary>
        public byte Rating { get; set; }

        /// <summary>色タグ</summary>
        public ColorItem Color { get; set; }

        /// <summary>コメント</summary>
        public string Comment { get; set; }

        /// <summary>キー</summary>
        public SearchableItem Key { get; set; }

        /// <summary>年</summary>
        public ushort Year { get; set; }

        /// <summary>ビットレート (kbps)</summary>
        public ushort Bitrate { get; set; }

        /// <summary>アートワーク ID (0 = なし)</summary>
        public uint ArtworkId { get; set; }

        /// <summary>データ参照</summary>
        public DataReference? DataRef { get; set; }

        /// <summary>
        /// DB サーバーの応答メッセージからメタデータをパースする。
        /// beat-link ではメニューアイテムの複数応答から各フィールドを抽出する。
        /// </summary>
        public static TrackMetadata ParseFromMenuItems(IReadOnlyList<Message> menuItems)
        {
            if (menuItems == null || menuItems.Count == 0) return null;

            string title = string.Empty;
            SearchableItem artist = null, album = null, genre = null, label = null, key = null;
            ushort duration = 0, bpm = 0, year = 0, bitrate = 0;
            byte rating = 0;
            uint artworkId = 0, rekordboxId = 0;
            ColorItem color = null;
            string comment = null;

            foreach (var item in menuItems)
            {
                // メニューアイテムの各フィールドをタイプに応じて解析
                // beat-link では MenuItem type byte で種別を判別
                // ここでは NumberField / StringField の位置に基づいて抽出

                if (item.Arguments.Count >= 3)
                {
                    var typeField = item.GetNumberArg(0);
                    var stringField1 = item.GetStringArg(1);
                    var stringField2 = item.GetStringArg(2);

                    if (typeField == null) continue;

                    uint itemType = typeField.Value;
                    string str1 = stringField1 != null ? stringField1.Value : string.Empty;

                    switch (itemType)
                    {
                        case 0x01: // Title
                            title = str1;
                            break;
                        case 0x02: // Artist
                            artist = new SearchableItem { Label = str1 };
                            break;
                        case 0x03: // Album
                            album = new SearchableItem { Label = str1 };
                            break;
                        case 0x06: // Genre
                            genre = new SearchableItem { Label = str1 };
                            break;
                        case 0x07: // Label
                            label = new SearchableItem { Label = str1 };
                            break;
                        case 0x0A: // Key
                            key = new SearchableItem { Label = str1 };
                            break;
                        case 0x0D: // Duration + BPM 等
                            // 追加の NumberField から値を取得
                            if (item.Arguments.Count >= 5)
                            {
                                var durField = item.GetNumberArg(3);
                                var bpmField = item.GetNumberArg(4);
                                if (durField != null) duration = (ushort)durField.Value;
                                if (bpmField != null) bpm = (ushort)bpmField.Value;
                            }
                            break;
                        case 0x23: // Comment
                            comment = str1;
                            break;
                    }
                }
            }

            return new TrackMetadata
            {
                RekordboxId = rekordboxId,
                Title = title,
                Artist = artist,
                Album = album,
                Genre = genre,
                Label = label,
                Duration = duration,
                Bpm = bpm,
                Rating = rating,
                Color = color,
                Comment = comment,
                Key = key,
                Year = year,
                Bitrate = bitrate,
                ArtworkId = artworkId,
            };
        }

        /// <summary>
        /// 手動でメタデータを構築する (テスト・デバッグ用)。
        /// </summary>
        public static TrackMetadata Create(
            uint rekordboxId, string title, string artist = null, string album = null,
            ushort duration = 0, ushort bpm = 0, string genre = null, string comment = null)
        {
            return new TrackMetadata
            {
                RekordboxId = rekordboxId,
                Title = title,
                Artist = artist != null ? new SearchableItem(0, artist) : null,
                Album = album != null ? new SearchableItem(0, album) : null,
                Genre = genre != null ? new SearchableItem(0, genre) : null,
                Duration = duration,
                Bpm = bpm,
                Comment = comment,
            };
        }

        public override string ToString()
        {
            var artistStr = Artist != null ? Artist.Label : "Unknown";
            return $"\"{Title}\" by {artistStr} [{Duration}s] {BpmValue:F1} BPM";
        }
    }
}
