using System;
using ProLink_NET.Models;

namespace ProLink_NET.Network
{
    /// <summary>
    /// テンポマスターを追跡するクラス。
    /// beat-link の内部マスター追跡ロジックに対応。
    /// VirtualCdj のステータスイベントとBeatFinder のビートイベントを購読し、
    /// 現在のテンポマスターとそのBPMを追跡する。
    /// </summary>
    public class MasterFinder : IDisposable
    {
        private readonly VirtualCdj _virtualCdj;
        private readonly BeatFinder _beatFinder;
        private bool _disposed;

        /// <summary>現在のテンポマスターのデバイス番号 (0 = 不明)</summary>
        public byte MasterDeviceNumber { get; private set; }

        /// <summary>現在のマスターテンポ (BPM)</summary>
        public double MasterTempo { get; private set; }

        /// <summary>最後に受信したマスターのステータス</summary>
        public DeviceUpdate CurrentMaster { get; private set; }

        /// <summary>マスターが変更された時に発火する。</summary>
        public event EventHandler<DeviceUpdate> MasterChanged;

        /// <summary>マスターテンポが変更された時に発火する。</summary>
        public event EventHandler<double> MasterTempoChanged;

        /// <summary>
        /// MasterFinder を作成する。
        /// </summary>
        /// <param name="virtualCdj">ステータスパケットの受信元</param>
        /// <param name="beatFinder">ビートパケットの受信元 (任意)</param>
        public MasterFinder(VirtualCdj virtualCdj, BeatFinder beatFinder = null)
        {
            _virtualCdj = virtualCdj ?? throw new ArgumentNullException(nameof(virtualCdj));
            _beatFinder = beatFinder;

            _virtualCdj.CdjStatusReceived += OnCdjStatusReceived;
            _virtualCdj.MixerStatusReceived += OnMixerStatusReceived;

            if (_beatFinder != null)
            {
                _beatFinder.BeatReceived += OnBeatReceived;
            }
        }

        private void OnCdjStatusReceived(object sender, CdjStatus status)
        {
            if (status.IsTempoMaster)
            {
                UpdateMaster(status.DeviceNumber, status.EffectiveTempo, status);
            }
            else if (MasterDeviceNumber == status.DeviceNumber)
            {
                // このデバイスがマスターだったがマスターではなくなった
                UpdateMaster(0, 0, null);
            }
        }

        private void OnMixerStatusReceived(object sender, MixerStatus status)
        {
            if (status.IsTempoMaster)
            {
                UpdateMaster(status.DeviceNumber, status.EffectiveTempo, status);
            }
            else if (MasterDeviceNumber == status.DeviceNumber)
            {
                UpdateMaster(0, 0, null);
            }
        }

        private void OnBeatReceived(object sender, Beat beat)
        {
            if (beat.IsMaster)
            {
                // ビートパケットからもマスター情報を取得できる
                if (MasterDeviceNumber != beat.DeviceNumber)
                {
                    UpdateMaster(beat.DeviceNumber, beat.EffectiveTempo, null);
                }
            }
        }

        private void UpdateMaster(byte deviceNumber, double tempo, DeviceUpdate update)
        {
            bool masterChanged = MasterDeviceNumber != deviceNumber;
            bool tempoChanged = Math.Abs(MasterTempo - tempo) > 0.001;

            MasterDeviceNumber = deviceNumber;
            CurrentMaster = update;

            if (masterChanged)
            {
                MasterChanged?.Invoke(this, update);
            }

            if (tempoChanged)
            {
                MasterTempo = tempo;
                MasterTempoChanged?.Invoke(this, tempo);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _virtualCdj.CdjStatusReceived -= OnCdjStatusReceived;
            _virtualCdj.MixerStatusReceived -= OnMixerStatusReceived;

            if (_beatFinder != null)
            {
                _beatFinder.BeatReceived -= OnBeatReceived;
            }

            GC.SuppressFinalize(this);
        }
    }
}
