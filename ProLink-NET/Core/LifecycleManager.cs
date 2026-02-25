using System;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Network;

namespace ProLink_NET.Core
{
    /// <summary>
    /// 全サービスのライフサイクルを統合管理するクラス。
    /// </summary>
    public class LifecycleManager : IDisposable
    {
        private bool _disposed;

        /// <summary>デバイス発見サービス</summary>
        public DeviceFinder DeviceFinder { get; }

        /// <summary>仮想CDJサービス</summary>
        public VirtualCdj VirtualCdj { get; }

        /// <summary>ビート検出サービス</summary>
        public BeatFinder BeatFinder { get; }

        /// <summary>テンポマスター追跡サービス</summary>
        public MasterFinder MasterFinder { get; }

        /// <summary>On-Air 状態追跡サービス</summary>
        public OnAirFinder OnAirFinder { get; }

        /// <summary>トラック時間追跡サービス</summary>
        public TimeFinder TimeFinder { get; }

        /// <summary>全サービス実行中か否か</summary>
        public bool IsRunning { get; private set; }

        /// <summary>ライフサイクル状態変更時に発火する。</summary>
        public event EventHandler<LifecycleState> StateChanged;

        /// <summary>
        /// LifecycleManager を作成する。
        /// </summary>
        /// <param name="deviceName">VirtualCdj のデバイス名</param>
        /// <param name="deviceNumber">VirtualCdj のデバイス番号 (0 = 自動)</param>
        public LifecycleManager(string deviceName = null, byte deviceNumber = 0)
        {
            DeviceFinder = new DeviceFinder();
            BeatFinder = new BeatFinder();
            VirtualCdj = new VirtualCdj(deviceName ?? "ProLink-NET", deviceNumber);
            MasterFinder = new MasterFinder(VirtualCdj, BeatFinder);
            OnAirFinder = new OnAirFinder(VirtualCdj);
            TimeFinder = new TimeFinder(VirtualCdj, BeatFinder);
        }

        /// <summary>
        /// 全サービスを順番に起動する。
        /// </summary>
        /// <param name="deviceDiscoveryWait">デバイス発見までの待機時間</param>
        /// <param name="ct">キャンセルトークン</param>
        public async Task StartAsync(TimeSpan? deviceDiscoveryWait = null, CancellationToken ct = default)
        {
            if (IsRunning)
                throw new InvalidOperationException("LifecycleManager is already running.");

            if (deviceDiscoveryWait == null)
                deviceDiscoveryWait = TimeSpan.FromSeconds(1);

            try
            {
                // 1. DeviceFinder
                StateChanged?.Invoke(this, LifecycleState.StartingDeviceFinder);
                await DeviceFinder.StartAsync(ct);

                // 2. デバイス発見待ち
                StateChanged?.Invoke(this, LifecycleState.WaitingForDevices);
                await Task.Delay(deviceDiscoveryWait.Value, ct);

                // 3. VirtualCdj
                StateChanged?.Invoke(this, LifecycleState.StartingVirtualCdj);
                await VirtualCdj.StartAsync(DeviceFinder, ct);

                // 4. BeatFinder
                StateChanged?.Invoke(this, LifecycleState.StartingBeatFinder);
                await BeatFinder.StartAsync(ct);

                IsRunning = true;
                StateChanged?.Invoke(this, LifecycleState.Running);
            }
            catch (Exception)
            {
                // 部分起動の場合はクリーンアップ
                await StopAsync();
                throw;
            }
        }

        /// <summary>
        /// 全サービスを逆順で停止する。
        /// </summary>
        public async Task StopAsync()
        {
            StateChanged?.Invoke(this, LifecycleState.Stopping);

            await BeatFinder.StopAsync();
            await VirtualCdj.StopAsync();
            await DeviceFinder.StopAsync();

            IsRunning = false;
            StateChanged?.Invoke(this, LifecycleState.Stopped);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopAsync().GetAwaiter().GetResult();

            TimeFinder.Dispose();
            OnAirFinder.Dispose();
            MasterFinder.Dispose();
            BeatFinder.Dispose();
            VirtualCdj.Dispose();
            DeviceFinder.Dispose();

            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// LifecycleManager の状態。
    /// </summary>
    public enum LifecycleState
    {
        Stopped,
        StartingDeviceFinder,
        WaitingForDevices,
        StartingVirtualCdj,
        StartingBeatFinder,
        Running,
        Stopping,
    }
}
