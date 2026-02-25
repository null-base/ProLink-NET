using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace ProLink_NET.Network
{
    /// <summary>
    /// [互換レイヤー] 旧 DeviceListener クラス。
    /// 新しいコードでは <see cref="DeviceFinder"/> を使用してください。
    /// </summary>
    [Obsolete("Use DeviceFinder instead.")]
    public class DeviceListener : IDisposable
    {
        private readonly DeviceFinder _deviceFinder = new DeviceFinder();

        public async Task StartListeningAsync()
        {
            await _deviceFinder.StartAsync();
        }

        public void Stop() => _deviceFinder.StopAsync().GetAwaiter().GetResult();
        public void Dispose() => _deviceFinder.Dispose();
    }
}
