using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProLink_NET.Models;

namespace ProLink_NET.Network
{
    /// <summary>
    /// ビートパケットを受信するクラス。
    /// </summary>
    public class BeatFinder : IDisposable
    {
        public const int BeatPort = 50001;

        private UdpClient _udpClient;
        private CancellationTokenSource _cts;
        private Task _listenTask;
        private bool _disposed;

        public event EventHandler<Beat> BeatReceived;
        public event EventHandler<Exception> Error;

        public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

        public Task StartAsync(CancellationToken externalToken = default)
        {
            if (IsRunning)
                throw new InvalidOperationException("BeatFinder is already running.");

            _cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);

            _udpClient = new UdpClient();
            _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, BeatPort));

            var token = _cts.Token;
            _listenTask = Task.Run(() => ListenLoopAsync(token), token);

            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            if (_cts == null) return;
            _cts.Cancel();

            try { if (_listenTask != null) await _listenTask; }
            catch (OperationCanceledException) { }

            _udpClient?.Close();
            _udpClient?.Dispose();
            _udpClient = null;
            _cts.Dispose();
            _cts = null;
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var result = await _udpClient.ReceiveAsync();
                    if (ct.IsCancellationRequested) break;
                    ProcessPacket(result.Buffer, result.RemoteEndPoint);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        private void ProcessPacket(byte[] data, IPEndPoint remoteEndPoint)
        {
            try
            {
                var beat = Beat.Parse(data, remoteEndPoint.Address);
                if (beat != null)
                {
                    BeatReceived?.Invoke(this, beat);
                }
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, ex);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopAsync().GetAwaiter().GetResult();
            GC.SuppressFinalize(this);
        }
    }
}
