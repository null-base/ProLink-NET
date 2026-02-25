using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Models;

namespace ProLink_NET.Network
{
    /// <summary>
    /// [互換レイヤー] 旧 BeatListener クラス。
    /// 新しいコードでは <see cref="BeatFinder"/> を使用してください。
    /// このクラスは内部で BeatFinder に委譲します。
    /// </summary>
    [Obsolete("Use BeatFinder instead.")]
    public class BeatListener : IDisposable
    {
        private readonly BeatFinder _beatFinder = new BeatFinder();

        public event Action<Beat> OnBeatReceived;

        public async Task StartAsync(CancellationToken ct)
        {
            _beatFinder.BeatReceived += (sender, beat) => OnBeatReceived?.Invoke(beat);
            await _beatFinder.StartAsync(ct);
            // Block until cancelled
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException) { }
        }

        public async Task StopAsync() => await _beatFinder.StopAsync();
        public void Dispose() => _beatFinder.Dispose();
    }
}
