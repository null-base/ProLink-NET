using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace ProLink_NET.DbServer
{
    /// <summary>
    /// CDJ の DB サーバー (ポート12523) に接続する TCP クライアント。
    /// </summary>
    public class DbClient : IDisposable
    {
        public const int DefaultPort = 12523;

        private TcpClient _tcp;
        private NetworkStream _stream;
        private uint _transactionCounter;
        private readonly object _lock = new object();
        private bool _disposed;

        public byte RemoteDeviceNumber { get; }
        public byte LocalDeviceNumber { get; }
        public IPAddress RemoteAddress { get; }
        public bool IsConnected => _tcp != null && _tcp.Connected;

        public DbClient(IPAddress remoteAddress, byte remoteDeviceNumber, byte localDeviceNumber)
        {
            RemoteAddress = remoteAddress;
            RemoteDeviceNumber = remoteDeviceNumber;
            LocalDeviceNumber = localDeviceNumber;
        }

        public async Task ConnectAsync(CancellationToken ct = default)
        {
            _tcp = new TcpClient();
            await _tcp.ConnectAsync(RemoteAddress, DefaultPort);
            _stream = _tcp.GetStream();

            var setupMsg = new Message(
                NextTransactionId(),
                MessageType.Setup,
                new NumberField(LocalDeviceNumber));

            await SendMessageAsync(setupMsg, ct);
            var response = await ReceiveMessageAsync(ct);
        }

        public uint NextTransactionId()
        {
            lock (_lock)
            {
                return ++_transactionCounter;
            }
        }

        public async Task<Message> SendRequestAsync(Message request, CancellationToken ct = default)
        {
            await SendMessageAsync(request, ct);
            return await ReceiveMessageAsync(ct);
        }

        public async Task SendMessageAsync(Message message, CancellationToken ct = default)
        {
            if (_stream == null) throw new InvalidOperationException("Not connected.");
            byte[] data = message.ToBytes();
            await _stream.WriteAsync(data, 0, data.Length, ct);
            await _stream.FlushAsync(ct);
        }

        public async Task<Message> ReceiveMessageAsync(CancellationToken ct = default)
        {
            if (_stream == null) throw new InvalidOperationException("Not connected.");
            return await Message.ReadFromAsync(_stream, ct);
        }

        public Message BuildMetadataRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
        {
            return new Message(NextTransactionId(), MessageType.MetadataRequest,
                new NumberField(sourcePlayer), new NumberField((uint)slot), new NumberField(rekordboxId));
        }

        public Message BuildArtRequest(byte sourcePlayer, TrackSourceSlotId slot, uint artworkId)
        {
            return new Message(NextTransactionId(), MessageType.AlbumArtRequest,
                new NumberField(sourcePlayer), new NumberField((uint)slot), new NumberField(artworkId));
        }

        public Message BuildBeatGridRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
        {
            return new Message(NextTransactionId(), MessageType.BeatGridRequest,
                new NumberField(sourcePlayer), new NumberField((uint)slot), new NumberField(rekordboxId));
        }

        public Message BuildWaveformPreviewRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
        {
            return new Message(NextTransactionId(), MessageType.WaveformPreviewRequest,
                new NumberField(sourcePlayer), new NumberField((uint)slot), new NumberField(rekordboxId));
        }

        public Message BuildWaveformDetailRequest(byte sourcePlayer, TrackSourceSlotId slot, uint rekordboxId)
        {
            return new Message(NextTransactionId(), MessageType.WaveformDetailRequest,
                new NumberField(sourcePlayer), new NumberField((uint)slot), new NumberField(rekordboxId));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _stream?.Dispose();
            _tcp?.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public enum TrackSourceSlotId : uint
    {
        Unknown = 0,
        CdSlot = 1,
        SdSlot = 2,
        UsbSlot = 3,
        Collection = 4,
    }
}
