using System.Net;
using System.Net.Sockets;
using ProLink_NET.Models;

namespace ProLink_NET.Network;

/// <summary>
/// ビートパケットを受信するクラス。
/// beat-link の BeatFinder.java に対応。
/// ポート50001でビート情報をリッスンする。
/// </summary>
public class BeatFinder : IDisposable
{
    /// <summary>ビートパケットのポート</summary>
    public const int BeatPort = 50001;

    private UdpClient? _udpClient;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private bool _disposed;

    #region Events

    /// <summary>ビートパケットを受信した時に発火する。</summary>
    public event EventHandler<Beat>? BeatReceived;

    /// <summary>パケット受信エラー時に発火する (デバッグ用)。</summary>
    public event EventHandler<Exception>? Error;

    #endregion

    /// <summary>リスニング中か否か。</summary>
    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

    /// <summary>
    /// ビートリスナーを開始する。
    /// </summary>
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

    /// <summary>
    /// リスニングを停止する。
    /// </summary>
    public async Task StopAsync()
    {
        if (_cts == null) return;

        _cts.Cancel();

        try
        {
            if (_listenTask != null) await _listenTask;
        }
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
                var result = await _udpClient!.ReceiveAsync(ct);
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

