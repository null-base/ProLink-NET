using System;

namespace ProLink_NET.Data
{
    /// <summary>
    /// 波形プレビューデータ (低解像度)。
    /// beat-link の WaveformPreview.java に対応。
    /// CDJ のディスプレイに表示される全体波形。
    /// 通常 400 エントリで構成される。
    /// </summary>
    public class WaveformPreview
    {
        /// <summary>波形データ (各バイトが高さ/色情報を含む)</summary>
        public byte[] Data { get; }

        /// <summary>エントリ数</summary>
        public int SegmentCount => Data.Length;

        /// <summary>データ参照</summary>
        public DataReference? DataRef { get; set; }

        public WaveformPreview(byte[] data)
        {
            Data = data ?? Array.Empty<byte>();
        }

        /// <summary>
        /// 指定インデックスの波形高さを取得する (0-31)。
        /// beat-link では下位5ビットが高さ。
        /// </summary>
        public int GetHeight(int index)
        {
            if (index < 0 || index >= Data.Length) return 0;
            return Data[index] & 0x1F;
        }

        /// <summary>
        /// 指定インデックスの色情報を取得する (0-7)。
        /// beat-link では上位3ビットが色。
        /// </summary>
        public int GetColor(int index)
        {
            if (index < 0 || index >= Data.Length) return 0;
            return (Data[index] >> 5) & 0x07;
        }

        /// <summary>バイナリデータからパースする。</summary>
        public static WaveformPreview Parse(byte[] data)
        {
            if (data == null || data.Length == 0) return null;

            // ヘッダがある場合スキップ
            int headerSize = 0;
            if (data.Length > 420 && data.Length != 400)
            {
                // 一般的なヘッダサイズ
                headerSize = data.Length - 400;
                if (headerSize < 0) headerSize = 0;
            }

            byte[] waveform = new byte[data.Length - headerSize];
            Array.Copy(data, headerSize, waveform, 0, waveform.Length);

            return new WaveformPreview(waveform);
        }

        /// <summary>直接構築 (テスト用)。</summary>
        public static WaveformPreview Create(byte[] data) => new WaveformPreview(data);

        public override string ToString() => $"WaveformPreview[{SegmentCount} segments]";
    }

    /// <summary>
    /// 波形詳細データ (高解像度)。
    /// beat-link の WaveformDetail.java に対応。
    /// 各サンプルに高さと色の情報が含まれる。
    /// </summary>
    public class WaveformDetail
    {
        /// <summary>波形データ</summary>
        public byte[] Data { get; }

        /// <summary>フレーム数 (各フレーム = 2バイト)</summary>
        public int FrameCount => Data.Length / 2;

        /// <summary>データ参照</summary>
        public DataReference? DataRef { get; set; }

        public WaveformDetail(byte[] data)
        {
            Data = data ?? Array.Empty<byte>();
        }

        /// <summary>
        /// 指定フレームの波形高さを取得する。
        /// </summary>
        public int GetHeight(int frame)
        {
            int offset = frame * 2;
            if (offset < 0 || offset + 1 >= Data.Length) return 0;
            return Data[offset] & 0x1F;
        }

        /// <summary>
        /// 指定フレームの色情報を取得する。
        /// </summary>
        public int GetColor(int frame)
        {
            int offset = frame * 2;
            if (offset < 0 || offset + 1 >= Data.Length) return 0;
            return (Data[offset] >> 5) & 0x07;
        }

        /// <summary>
        /// 指定フレームの2バイト目（ブルーチャンネル等）を取得する。
        /// </summary>
        public int GetSecondByte(int frame)
        {
            int offset = frame * 2 + 1;
            if (offset < 0 || offset >= Data.Length) return 0;
            return Data[offset];
        }

        /// <summary>バイナリデータからパースする。</summary>
        public static WaveformDetail Parse(byte[] data)
        {
            if (data == null || data.Length < 2) return null;

            // ヘッダスキップの検出
            int headerSize = 0;
            if (data.Length > 0x24)
            {
                // 一般的なヘッダ
                headerSize = 0x24;
            }

            if (headerSize >= data.Length) headerSize = 0;

            byte[] waveform = new byte[data.Length - headerSize];
            Array.Copy(data, headerSize, waveform, 0, waveform.Length);

            return new WaveformDetail(waveform);
        }

        /// <summary>直接構築 (テスト用)。</summary>
        public static WaveformDetail Create(byte[] data) => new WaveformDetail(data);

        public override string ToString() => $"WaveformDetail[{FrameCount} frames]";
    }
}
