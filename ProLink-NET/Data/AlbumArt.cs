using System;

namespace ProLink_NET.Data
{
    /// <summary>
    /// アルバムアートワーク。
    /// beat-link の AlbumArt.java に対応。
    /// </summary>
    public class AlbumArt
    {
        /// <summary>画像データ (JPEG or PNG)</summary>
        public byte[] ImageData { get; }

        /// <summary>画像の MIME タイプ</summary>
        public string MimeType { get; }

        /// <summary>データ参照</summary>
        public DataReference? DataRef { get; set; }

        public AlbumArt(byte[] imageData, string mimeType = "image/jpeg")
        {
            ImageData = imageData ?? Array.Empty<byte>();
            MimeType = mimeType;
        }

        /// <summary>画像データがあるか</summary>
        public bool HasImage => ImageData.Length > 0;

        /// <summary>
        /// バイナリデータからパースする。
        /// JPEG/PNG のマジックバイトで MIME タイプを判定。
        /// </summary>
        public static AlbumArt Parse(byte[] data)
        {
            if (data == null || data.Length < 4) return null;

            // ヘッダスキップ: 画像データの開始位置を検出
            int imageStart = FindImageStart(data);
            if (imageStart < 0) return null;

            byte[] imageData = new byte[data.Length - imageStart];
            Array.Copy(data, imageStart, imageData, 0, imageData.Length);

            string mimeType = DetectMimeType(imageData);

            return new AlbumArt(imageData, mimeType);
        }

        /// <summary>直接構築 (テスト用)。</summary>
        public static AlbumArt Create(byte[] imageData, string mimeType = "image/jpeg")
        {
            return new AlbumArt(imageData, mimeType);
        }

        private static int FindImageStart(byte[] data)
        {
            // JPEG マジック: FF D8 FF
            for (int i = 0; i < data.Length - 2; i++)
            {
                if (data[i] == 0xFF && data[i + 1] == 0xD8 && data[i + 2] == 0xFF)
                    return i;
            }

            // PNG マジック: 89 50 4E 47
            for (int i = 0; i < data.Length - 3; i++)
            {
                if (data[i] == 0x89 && data[i + 1] == 0x50 && data[i + 2] == 0x4E && data[i + 3] == 0x47)
                    return i;
            }

            // 見つからない場合はデータ先頭とみなす
            return 0;
        }

        private static string DetectMimeType(byte[] data)
        {
            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
                return "image/jpeg";
            if (data.Length >= 4 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
                return "image/png";
            return "application/octet-stream";
        }

        public override string ToString() => $"AlbumArt[{MimeType}, {ImageData.Length} bytes]";
    }
}
