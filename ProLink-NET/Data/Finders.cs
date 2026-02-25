using System.Collections.Concurrent;
using ProLink_NET.DbServer;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Data;

/// <summary>
/// ビートグリッドを自動取得・キャッシュするサービス。
/// beat-link の BeatGridFinder に対応。
/// </summary>
public class BeatGridFinder : IDisposable
{
    private readonly VirtualCdj _virtualCdj;
    private readonly ConnectionManager? _connectionManager;
    private readonly ConcurrentDictionary<DataReference, BeatGrid> _cache = new();
    private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new();
    private bool _disposed;

    /// <summary>ビートグリッドが更新された時に発火する。</summary>
    public event EventHandler<(DataReference Ref, BeatGrid Grid)>? BeatGridUpdated;

    public BeatGridFinder(VirtualCdj virtualCdj, ConnectionManager? connectionManager = null)
    {
        _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
        _connectionManager = connectionManager;
        _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
    }

    private async void OnCdjStatusReceived(object? sender, CdjStatus status)
    {
        if (status.RekordboxId == 0) return;

        var dataRef = DataReference.FromCdjStatus(status);
        if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef)
            return;

        _loadedTracks[status.DeviceNumber] = dataRef;

        if (_cache.TryGetValue(dataRef, out var cached))
        {
            BeatGridUpdated?.Invoke(this, (dataRef, cached));
            return;
        }

        if (_connectionManager != null)
        {
            await FetchBeatGridAsync(dataRef);
        }
    }

    private async Task FetchBeatGridAsync(DataReference dataRef)
    {
        try
        {
            var client = _connectionManager?.GetClient(dataRef.PlayerNumber);
            if (client == null || !client.IsConnected) return;

            var slotId = (TrackSourceSlotId)(byte)dataRef.Slot;
            var request = client.BuildBeatGridRequest(dataRef.PlayerNumber, slotId, dataRef.RekordboxId);
            var response = await client.SendRequestAsync(request);

            var binaryArg = response.GetBinaryArg(response.Arguments.Count - 1);
            if (binaryArg != null)
            {
                var grid = BeatGrid.Parse(binaryArg.Value);
                if (grid != null)
                {
                    _cache[dataRef] = grid;
                    BeatGridUpdated?.Invoke(this, (dataRef, grid));
                }
            }
        }
        catch { /* 接続エラーは無視 */ }
    }

    /// <summary>指定データ参照のビートグリッドを取得する。</summary>
    public BeatGrid? GetBeatGrid(DataReference dataRef)
    {
        _cache.TryGetValue(dataRef, out var grid);
        return grid;
    }

    /// <summary>手動キャッシュ追加 (テスト用)。</summary>
    public void PutBeatGrid(DataReference dataRef, BeatGrid grid)
    {
        _cache[dataRef] = grid;
    }

    public void ClearCache() { _cache.Clear(); _loadedTracks.Clear(); }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// 波形データを自動取得・キャッシュするサービス。
/// beat-link の WaveformFinder に対応。
/// </summary>
public class WaveformFinder : IDisposable
{
    private readonly VirtualCdj _virtualCdj;
    private readonly ConnectionManager? _connectionManager;
    private readonly ConcurrentDictionary<DataReference, WaveformPreview> _previewCache = new();
    private readonly ConcurrentDictionary<DataReference, WaveformDetail> _detailCache = new();
    private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new();
    private bool _disposed;

    /// <summary>波形プレビューが更新された時に発火する。</summary>
    public event EventHandler<(DataReference Ref, WaveformPreview Preview)>? PreviewUpdated;

    /// <summary>波形詳細が更新された時に発火する。</summary>
    public event EventHandler<(DataReference Ref, WaveformDetail Detail)>? DetailUpdated;

    public WaveformFinder(VirtualCdj virtualCdj, ConnectionManager? connectionManager = null)
    {
        _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
        _connectionManager = connectionManager;
        _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
    }

    private async void OnCdjStatusReceived(object? sender, CdjStatus status)
    {
        if (status.RekordboxId == 0) return;

        var dataRef = DataReference.FromCdjStatus(status);
        if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef)
            return;

        _loadedTracks[status.DeviceNumber] = dataRef;

        if (_connectionManager != null)
        {
            await FetchWaveformsAsync(dataRef);
        }
    }

    private async Task FetchWaveformsAsync(DataReference dataRef)
    {
        try
        {
            var client = _connectionManager?.GetClient(dataRef.PlayerNumber);
            if (client == null || !client.IsConnected) return;

            var slotId = (TrackSourceSlotId)(byte)dataRef.Slot;

            // Preview
            if (!_previewCache.ContainsKey(dataRef))
            {
                var req = client.BuildWaveformPreviewRequest(dataRef.PlayerNumber, slotId, dataRef.RekordboxId);
                var resp = await client.SendRequestAsync(req);
                var bin = resp.GetBinaryArg(resp.Arguments.Count - 1);
                if (bin != null)
                {
                    var preview = WaveformPreview.Parse(bin.Value);
                    if (preview != null)
                    {
                        _previewCache[dataRef] = preview;
                        PreviewUpdated?.Invoke(this, (dataRef, preview));
                    }
                }
            }

            // Detail
            if (!_detailCache.ContainsKey(dataRef))
            {
                var req = client.BuildWaveformDetailRequest(dataRef.PlayerNumber, slotId, dataRef.RekordboxId);
                var resp = await client.SendRequestAsync(req);
                var bin = resp.GetBinaryArg(resp.Arguments.Count - 1);
                if (bin != null)
                {
                    var detail = WaveformDetail.Parse(bin.Value);
                    if (detail != null)
                    {
                        _detailCache[dataRef] = detail;
                        DetailUpdated?.Invoke(this, (dataRef, detail));
                    }
                }
            }
        }
        catch { /* 接続エラーは無視 */ }
    }

    public WaveformPreview? GetPreview(DataReference dataRef)
    {
        _previewCache.TryGetValue(dataRef, out var preview);
        return preview;
    }

    public WaveformDetail? GetDetail(DataReference dataRef)
    {
        _detailCache.TryGetValue(dataRef, out var detail);
        return detail;
    }

    public void PutPreview(DataReference dataRef, WaveformPreview preview) => _previewCache[dataRef] = preview;
    public void PutDetail(DataReference dataRef, WaveformDetail detail) => _detailCache[dataRef] = detail;
    public void ClearCache() { _previewCache.Clear(); _detailCache.Clear(); _loadedTracks.Clear(); }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// アルバムアートを自動取得・キャッシュするサービス。
/// beat-link の ArtFinder に対応。
/// </summary>
public class ArtFinder : IDisposable
{
    private readonly VirtualCdj _virtualCdj;
    private readonly ConnectionManager? _connectionManager;
    private readonly ConcurrentDictionary<DataReference, AlbumArt> _cache = new();
    private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new();
    private bool _disposed;

    /// <summary>アートが更新された時に発火する。</summary>
    public event EventHandler<(DataReference Ref, AlbumArt Art)>? ArtUpdated;

    public ArtFinder(VirtualCdj virtualCdj, ConnectionManager? connectionManager = null)
    {
        _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
        _connectionManager = connectionManager;
        _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
    }

    private async void OnCdjStatusReceived(object? sender, CdjStatus status)
    {
        if (status.RekordboxId == 0) return;

        var dataRef = DataReference.FromCdjStatus(status);
        if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef)
            return;

        _loadedTracks[status.DeviceNumber] = dataRef;

        if (_cache.ContainsKey(dataRef)) return;

        if (_connectionManager != null)
        {
            await FetchArtAsync(dataRef);
        }
    }

    private async Task FetchArtAsync(DataReference dataRef)
    {
        try
        {
            var client = _connectionManager?.GetClient(dataRef.PlayerNumber);
            if (client == null || !client.IsConnected) return;

            var slotId = (TrackSourceSlotId)(byte)dataRef.Slot;
            var req = client.BuildArtRequest(dataRef.PlayerNumber, slotId, dataRef.RekordboxId);
            var resp = await client.SendRequestAsync(req);
            var bin = resp.GetBinaryArg(resp.Arguments.Count - 1);
            if (bin != null)
            {
                var art = AlbumArt.Parse(bin.Value);
                if (art != null)
                {
                    _cache[dataRef] = art;
                    ArtUpdated?.Invoke(this, (dataRef, art));
                }
            }
        }
        catch { /* 接続エラーは無視 */ }
    }

    public AlbumArt? GetArt(DataReference dataRef)
    {
        _cache.TryGetValue(dataRef, out var art);
        return art;
    }

    public void PutArt(DataReference dataRef, AlbumArt art) => _cache[dataRef] = art;
    public void ClearCache() { _cache.Clear(); _loadedTracks.Clear(); }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
        GC.SuppressFinalize(this);
    }
}

