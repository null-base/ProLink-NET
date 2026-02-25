using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Core
{
    /// <summary>
    /// 各デッキのトラック再生時間/位置情報を追跡するクラス。
    /// </summary>
    public class TimeFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly BeatFinder _beatFinder;
        private readonly ConcurrentDictionary<byte, TrackPositionInfo> _positions = new ConcurrentDictionary<byte, TrackPositionInfo>();
        private bool _disposed;

        /// <summary>再生位置が更新された時に発火する。</summary>
        public event EventHandler<TrackPositionInfo> PositionUpdated;

        public TimeFinder(VirtualCdj virtualCdj, BeatFinder beatFinder = null)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _beatFinder = beatFinder;

            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
            if (_beatFinder != null)
            {
                _beatFinder.BeatReceived += OnBeatReceived;
            }
        }

        private void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            var info = new TrackPositionInfo
            {
                DeviceNumber = status.DeviceNumber,
                BeatNumber = status.BeatNumber,
                BeatWithinBar = status.BeatWithinBar,
                Bpm = status.EffectiveTempo,
                IsPlaying = status.IsPlaying,
                TrackNumber = status.TrackNumber,
                Timestamp = status.Timestamp,
            };

            // BPM からおおよその再生時間を推定
            if (status.EffectiveTempo > 0 && status.BeatNumber > 0)
            {
                // 1拍の秒数 = 60 / BPM
                double secondsPerBeat = 60.0 / status.EffectiveTempo;
                info.EstimatedTimeSeconds = status.BeatNumber * secondsPerBeat;
            }

            _positions[status.DeviceNumber] = info;
            PositionUpdated?.Invoke(this, info);
        }

        private void OnBeatReceived(object sender, Beat beat)
        {
            // ビートパケットからも位置情報を更新 (より高い解像度)
            if (_positions.TryGetValue(beat.DeviceNumber, out var existing))
            {
                var updated = new TrackPositionInfo
                {
                    DeviceNumber = existing.DeviceNumber,
                    BeatNumber = existing.BeatNumber,
                    BeatWithinBar = beat.BeatWithinBar,
                    Bpm = beat.EffectiveTempo,
                    IsPlaying = existing.IsPlaying,
                    TrackNumber = existing.TrackNumber,
                    EstimatedTimeSeconds = existing.EstimatedTimeSeconds,
                    Timestamp = beat.Timestamp,
                };
                _positions[beat.DeviceNumber] = updated;
            }
        }

        /// <summary>
        /// 指定デバイスの最新の再生位置情報を取得する。
        /// </summary>
        public TrackPositionInfo? GetPosition(byte deviceNumber)
        {
            if (_positions.TryGetValue(deviceNumber, out var info))
                return info;
            return null;
        }

        /// <summary>
        /// 全デバイスの再生位置情報を取得する。
        /// </summary>
        public IReadOnlyDictionary<byte, TrackPositionInfo> GetAllPositions()
        {
            return new Dictionary<byte, TrackPositionInfo>(_positions);
        }

        /// <summary>
        /// 指定デバイスの推定経過時間(秒)を取得する。
        /// ビート番号とBPMから算出。
        /// </summary>
        public double? GetEstimatedTimeSeconds(byte deviceNumber)
        {
            var pos = GetPosition(deviceNumber);
            if (pos.HasValue)
                return pos.Value.EstimatedTimeSeconds;
            return null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
            if (_beatFinder != null)
            {
                _beatFinder.BeatReceived -= OnBeatReceived;
            }
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// トラックの再生位置情報を表す構造体。
    /// </summary>
    public struct TrackPositionInfo
    {
        public byte DeviceNumber { get; set; }
        public uint BeatNumber { get; set; }
        public int BeatWithinBar { get; set; }
        public double Bpm { get; set; }
        public bool IsPlaying { get; set; }
        public ushort TrackNumber { get; set; }
        public double EstimatedTimeSeconds { get; set; }
        public DateTimeOffset Timestamp { get; set; }

        public override string ToString()
        {
            var time = TimeSpan.FromSeconds(EstimatedTimeSeconds);
            return $"Track#{TrackNumber} Beat:{BeatNumber} ({BeatWithinBar}/4) " +
                   $"BPM:{Bpm:F2} Time:{time:mm\\:ss} Playing:{IsPlaying}";
        }
    }
}
