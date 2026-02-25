using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using ProLink_NET.DbServer;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Data
{
    public class BeatGridFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly ConnectionManager _connectionManager;
        private readonly ConcurrentDictionary<DataReference, BeatGrid> _cache = new ConcurrentDictionary<DataReference, BeatGrid>();
        private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new ConcurrentDictionary<byte, DataReference>();
        private bool _disposed;

        public event EventHandler<BeatGridUpdatedEventArgs> BeatGridUpdated;

        public BeatGridFinder(VirtualCdj virtualCdj, ConnectionManager connectionManager = null)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _connectionManager = connectionManager;
            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
        }

        private async void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            if (status.RekordboxId == 0) return;
            var dataRef = DataReference.FromCdjStatus(status);
            if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef) return;
            _loadedTracks[status.DeviceNumber] = dataRef;
            if (_cache.TryGetValue(dataRef, out var cached))
            {
                BeatGridUpdated?.Invoke(this, new BeatGridUpdatedEventArgs(dataRef, cached));
                return;
            }
            if (_connectionManager != null) await FetchBeatGridAsync(dataRef);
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
                        BeatGridUpdated?.Invoke(this, new BeatGridUpdatedEventArgs(dataRef, grid));
                    }
                }
            }
            catch { }
        }

        public BeatGrid GetBeatGrid(DataReference dataRef)
        {
            _cache.TryGetValue(dataRef, out var grid);
            return grid;
        }

        public void PutBeatGrid(DataReference dataRef, BeatGrid grid) { _cache[dataRef] = grid; }
        public void ClearCache() { _cache.Clear(); _loadedTracks.Clear(); }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
            GC.SuppressFinalize(this);
        }
    }

    public class BeatGridUpdatedEventArgs : EventArgs
    {
        public DataReference Ref { get; }
        public BeatGrid Grid { get; }
        public BeatGridUpdatedEventArgs(DataReference r, BeatGrid g) { Ref = r; Grid = g; }
    }

    public class WaveformFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly ConnectionManager _connectionManager;
        private readonly ConcurrentDictionary<DataReference, WaveformPreview> _previewCache = new ConcurrentDictionary<DataReference, WaveformPreview>();
        private readonly ConcurrentDictionary<DataReference, WaveformDetail> _detailCache = new ConcurrentDictionary<DataReference, WaveformDetail>();
        private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new ConcurrentDictionary<byte, DataReference>();
        private bool _disposed;

        public event EventHandler<WaveformPreviewUpdatedEventArgs> PreviewUpdated;
        public event EventHandler<WaveformDetailUpdatedEventArgs> DetailUpdated;

        public WaveformFinder(VirtualCdj virtualCdj, ConnectionManager connectionManager = null)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _connectionManager = connectionManager;
            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
        }

        private async void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            if (status.RekordboxId == 0) return;
            var dataRef = DataReference.FromCdjStatus(status);
            if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef) return;
            _loadedTracks[status.DeviceNumber] = dataRef;
            if (_connectionManager != null) await FetchWaveformsAsync(dataRef);
        }

        private async Task FetchWaveformsAsync(DataReference dataRef)
        {
            try
            {
                var client = _connectionManager?.GetClient(dataRef.PlayerNumber);
                if (client == null || !client.IsConnected) return;
                var slotId = (TrackSourceSlotId)(byte)dataRef.Slot;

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
                            PreviewUpdated?.Invoke(this, new WaveformPreviewUpdatedEventArgs(dataRef, preview));
                        }
                    }
                }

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
                            DetailUpdated?.Invoke(this, new WaveformDetailUpdatedEventArgs(dataRef, detail));
                        }
                    }
                }
            }
            catch { }
        }

        public WaveformPreview GetPreview(DataReference dataRef) { _previewCache.TryGetValue(dataRef, out var p); return p; }
        public WaveformDetail GetDetail(DataReference dataRef) { _detailCache.TryGetValue(dataRef, out var d); return d; }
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

    public class WaveformPreviewUpdatedEventArgs : EventArgs
    {
        public DataReference Ref { get; }
        public WaveformPreview Preview { get; }
        public WaveformPreviewUpdatedEventArgs(DataReference r, WaveformPreview p) { Ref = r; Preview = p; }
    }

    public class WaveformDetailUpdatedEventArgs : EventArgs
    {
        public DataReference Ref { get; }
        public WaveformDetail Detail { get; }
        public WaveformDetailUpdatedEventArgs(DataReference r, WaveformDetail d) { Ref = r; Detail = d; }
    }

    public class ArtFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly ConnectionManager _connectionManager;
        private readonly ConcurrentDictionary<DataReference, AlbumArt> _cache = new ConcurrentDictionary<DataReference, AlbumArt>();
        private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new ConcurrentDictionary<byte, DataReference>();
        private bool _disposed;

        public event EventHandler<ArtUpdatedEventArgs> ArtUpdated;

        public ArtFinder(VirtualCdj virtualCdj, ConnectionManager connectionManager = null)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _connectionManager = connectionManager;
            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
        }

        private async void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            if (status.RekordboxId == 0) return;
            var dataRef = DataReference.FromCdjStatus(status);
            if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef) return;
            _loadedTracks[status.DeviceNumber] = dataRef;
            if (_cache.ContainsKey(dataRef)) return;
            if (_connectionManager != null) await FetchArtAsync(dataRef);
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
                        ArtUpdated?.Invoke(this, new ArtUpdatedEventArgs(dataRef, art));
                    }
                }
            }
            catch { }
        }

        public AlbumArt GetArt(DataReference dataRef) { _cache.TryGetValue(dataRef, out var art); return art; }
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

    public class ArtUpdatedEventArgs : EventArgs
    {
        public DataReference Ref { get; }
        public AlbumArt Art { get; }
        public ArtUpdatedEventArgs(DataReference r, AlbumArt a) { Ref = r; Art = a; }
    }
}
