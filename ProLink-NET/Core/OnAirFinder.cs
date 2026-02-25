using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Core
{
    /// <summary>
    /// 各CDJの On-Air 状態を追跡するクラス。
    /// beat-link では CdjStatus の isOnAir() フラグに基づき、
    /// どのデッキがミキサーのチャンネルフェーダーが上がっていて
    /// 実際にPAに音が出ているかを追跡する。
    /// </summary>
    public class OnAirFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly ConcurrentDictionary<byte, bool> _onAirState = new ConcurrentDictionary<byte, bool>();
        private bool _disposed;

        /// <summary>
        /// On-Air 状態が変更された時に発火する。
        /// (DeviceNumber, IsOnAir) のペアが通知される。
        /// </summary>
        public event EventHandler<OnAirChangedEventArgs> OnAirChanged;

        public OnAirFinder(VirtualCdj virtualCdj)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
        }

        private void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            bool currentOnAir = status.IsOnAir;
            bool changed = false;

            _onAirState.AddOrUpdate(
                status.DeviceNumber,
                key => { changed = true; return currentOnAir; },
                (key, oldValue) => { changed = (oldValue != currentOnAir); return currentOnAir; });

            if (changed)
            {
                OnAirChanged?.Invoke(this, new OnAirChangedEventArgs(status.DeviceNumber, currentOnAir));
            }
        }

        /// <summary>
        /// 指定したデバイスが On-Air かどうかを取得する。
        /// </summary>
        public bool IsOnAir(byte deviceNumber)
        {
            return _onAirState.TryGetValue(deviceNumber, out var onAir) && onAir;
        }

        /// <summary>
        /// 全デバイスの On-Air 状態を取得する。
        /// </summary>
        public IReadOnlyDictionary<byte, bool> GetAllOnAirStates()
        {
            return new Dictionary<byte, bool>(_onAirState);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// On-Air 状態変更イベントの引数。
    /// </summary>
    public class OnAirChangedEventArgs : EventArgs
    {
        public byte DeviceNumber { get; }
        public bool IsOnAir { get; }

        public OnAirChangedEventArgs(byte deviceNumber, bool isOnAir)
        {
            DeviceNumber = deviceNumber;
            IsOnAir = isOnAir;
        }
    }
}
