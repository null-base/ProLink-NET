using System.Collections.Concurrent;
using ProLink_NET.DbServer;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Data;

/// <summary>
/// トラックメタデータを自動取得・キャッシュするサービス。
/// beat-link の MetadataFinder.java に対応。
/// </summary>
public class MetadataFinder : IDisposable
{
    private readonly VirtualCdj _virtualCdj;
    private readonly ConnectionManager? _connectionManager;
    private readonly ConcurrentDictionary<DataReference, TrackMetadata> _cache = new();
    private readonly ConcurrentDictionary<byte, DataReference> _loadedTracks = new();
    private bool _disposed;

    /// <summary>メタデータが更新された時に発火する。</summary>
    public event EventHandler<(DataReference Ref, TrackMetadata Metadata)>? MetadataUpdated;

    /// <summary>メタデータ取得エラー時に発火する。</summary>
    public event EventHandler<(DataReference Ref, Exception Error)>? MetadataError;

    public MetadataFinder(VirtualCdj virtualCdj, ConnectionManager? connectionManager = null)
    {
        _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
        _connectionManager = connectionManager;
        _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
    }

    private async void OnCdjStatusReceived(object? sender, CdjStatus status)
    {
        if (status.RekordboxId == 0) return;

        var dataRef = DataReference.FromCdjStatus(status);

        // 既に同じトラックがロード済みならスキップ
        if (_loadedTracks.TryGetValue(status.DeviceNumber, out var existing) && existing == dataRef)
            return;

        _loadedTracks[status.DeviceNumber] = dataRef;

        // キャッシュにあればそれを通知
        if (_cache.TryGetValue(dataRef, out var cached))
        {
            MetadataUpdated?.Invoke(this, (dataRef, cached));
            return;
        }

        // DB サーバーから取得を試みる
        if (_connectionManager != null)
        {
            await FetchMetadataAsync(dataRef);
        }
    }

    private async Task FetchMetadataAsync(DataReference dataRef)
    {
        try
        {
            var client = _connectionManager?.GetClient(dataRef.PlayerNumber);
            if (client == null || !client.IsConnected) return;

            var slotId = (TrackSourceSlotId)(byte)dataRef.Slot;
            var request = client.BuildMetadataRequest(dataRef.PlayerNumber, slotId, dataRef.RekordboxId);
            var response = await client.SendRequestAsync(request);

            // レスポンスからメタデータをパース
            var metadata = TrackMetadata.ParseFromMenuItems(new[] { response });
            if (metadata != null)
            {
                _cache[dataRef] = metadata;
                MetadataUpdated?.Invoke(this, (dataRef, metadata));
            }
        }
        catch (Exception ex)
        {
            MetadataError?.Invoke(this, (dataRef, ex));
        }
    }

    /// <summary>指定データ参照のメタデータを取得する (キャッシュから)。</summary>
    public TrackMetadata? GetMetadata(DataReference dataRef)
    {
        _cache.TryGetValue(dataRef, out var metadata);
        return metadata;
    }

    /// <summary>指定プレイヤーにロードされているトラックのメタデータを取得する。</summary>
    public TrackMetadata? GetMetadataForPlayer(byte playerNumber)
    {
        if (!_loadedTracks.TryGetValue(playerNumber, out var dataRef)) return null;
        return GetMetadata(dataRef);
    }

    /// <summary>手動でメタデータをキャッシュに追加する (テスト用)。</summary>
    public void PutMetadata(DataReference dataRef, TrackMetadata metadata)
    {
        _cache[dataRef] = metadata;
    }

    /// <summary>キャッシュをクリアする。</summary>
    public void ClearCache()
    {
        _cache.Clear();
        _loadedTracks.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
        GC.SuppressFinalize(this);
    }
}

