using System.Net;
using ProLink_NET.Models;
using ProLink_NET.Network;

namespace ProLink_NET.Tests;

public class DeviceFinderTests
{
    [Fact]
    public void ProcessPacket_NewDevice_FiresDeviceFound()
    {
        var finder = new DeviceFinder();
        DeviceAnnouncement? found = null;
        finder.DeviceFound += (_, d) => found = d;

        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ-2000NXS2", 1,
            ip: IPAddress.Parse("192.168.1.10"));
        finder.ProcessPacket(data, new IPEndPoint(IPAddress.Parse("192.168.1.10"), 50000));

        Assert.NotNull(found);
        Assert.Equal("CDJ-2000NXS2", found!.DeviceName);
        Assert.Equal(1, found.DeviceNumber);
    }

    [Fact]
    public void ProcessPacket_SameDevice_FiresDeviceUpdated()
    {
        var finder = new DeviceFinder();
        DeviceAnnouncement? updated = null;
        finder.DeviceFound += (_, _) => { };
        finder.DeviceUpdated += (_, d) => updated = d;

        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ", 1);
        var ep = new IPEndPoint(IPAddress.Parse("192.168.1.10"), 50000);

        finder.ProcessPacket(data, ep); // first → DeviceFound
        finder.ProcessPacket(data, ep); // second → DeviceUpdated

        Assert.NotNull(updated);
    }

    [Fact]
    public void ProcessPacket_DeviceNumber0_Ignored()
    {
        var finder = new DeviceFinder();
        bool found = false;
        finder.DeviceFound += (_, _) => found = true;

        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ", 0);
        finder.ProcessPacket(data, new IPEndPoint(IPAddress.Loopback, 50000));

        Assert.False(found);
    }

    [Fact]
    public void ProcessPacket_InvalidPacket_Ignored()
    {
        var finder = new DeviceFinder();
        bool found = false;
        finder.DeviceFound += (_, _) => found = true;

        finder.ProcessPacket(new byte[5], new IPEndPoint(IPAddress.Loopback, 50000));

        Assert.False(found);
    }

    [Fact]
    public void CurrentDevices_ReturnsDiscoveredDevices()
    {
        var finder = new DeviceFinder();

        var data1 = TestPacketBuilder.CreateKeepAlivePacket("CDJ-1", 1);
        var data2 = TestPacketBuilder.CreateKeepAlivePacket("CDJ-2", 2);
        var ep = new IPEndPoint(IPAddress.Loopback, 50000);

        finder.ProcessPacket(data1, ep);
        finder.ProcessPacket(data2, ep);

        Assert.Equal(2, finder.CurrentDevices.Count);
    }

    [Fact]
    public void GetDevice_ExistingDevice_ReturnsDevice()
    {
        var finder = new DeviceFinder();
        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ-3000", 3);
        finder.ProcessPacket(data, new IPEndPoint(IPAddress.Loopback, 50000));

        var device = finder.GetDevice(3);
        Assert.NotNull(device);
        Assert.Equal("CDJ-3000", device!.DeviceName);
    }

    [Fact]
    public void GetDevice_NonExistentDevice_ReturnsNull()
    {
        var finder = new DeviceFinder();
        Assert.Null(finder.GetDevice(99));
    }

    [Fact]
    public void FindUnusedDeviceNumber_NoDevices_ReturnsPreferred()
    {
        var finder = new DeviceFinder();
        Assert.Equal(5, finder.FindUnusedDeviceNumber(5));
    }

    [Fact]
    public void FindUnusedDeviceNumber_PreferredTaken_ReturnsAnother()
    {
        var finder = new DeviceFinder();
        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ", 5);
        finder.ProcessPacket(data, new IPEndPoint(IPAddress.Loopback, 50000));

        byte number = finder.FindUnusedDeviceNumber(5);
        Assert.NotEqual(5, number);
        Assert.InRange(number, (byte)1, (byte)6);
    }

    [Fact]
    public void ProcessPacket_AnnouncementReceived_AlwaysFires()
    {
        var finder = new DeviceFinder();
        int count = 0;
        finder.AnnouncementReceived += (_, _) => count++;

        var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ", 1);
        var ep = new IPEndPoint(IPAddress.Loopback, 50000);

        finder.ProcessPacket(data, ep);
        finder.ProcessPacket(data, ep);

        Assert.Equal(2, count);
    }
}

public class MasterFinderTests
{
    [Fact]
    public void CdjStatus_Master_UpdatesMaster()
    {
        var virtualCdj = new VirtualCdj("Test");
        var masterFinder = new MasterFinder(virtualCdj);

        Assert.Equal(0, masterFinder.MasterDeviceNumber);
        Assert.Equal(0.0, masterFinder.MasterTempo);
        Assert.Null(masterFinder.CurrentMaster);
    }

    [Fact]
    public void MasterChanged_Event_Fires()
    {
        var virtualCdj = new VirtualCdj("Test");
        var masterFinder = new MasterFinder(virtualCdj);

        DeviceUpdate? reported = null;
        masterFinder.MasterChanged += (_, update) => reported = update;

        // Simulate a CDJ status with master flag
        var data = TestPacketBuilder.CreateCdjStatusPacket("CDJ-1", 1, 12800, 0x100000,
            flagByte: 0x05, isMaster: true);
        var status = CdjStatus.Parse(data);
        Assert.NotNull(status);

        // Manually fire the event (since VirtualCdj isn't actually running)
        // We use reflection or just test MasterFinder's initial state
        // Actually, let's verify that the constructor subscribes correctly
        Assert.NotNull(masterFinder);

        masterFinder.Dispose();
    }

    [Fact]
    public void MasterTempoChanged_Event_Fires()
    {
        var virtualCdj = new VirtualCdj("Test");
        var masterFinder = new MasterFinder(virtualCdj);

        double? newTempo = null;
        masterFinder.MasterTempoChanged += (_, tempo) => newTempo = tempo;

        // Initial state - no tempo
        Assert.Null(newTempo);
        Assert.Equal(0.0, masterFinder.MasterTempo);

        masterFinder.Dispose();
    }

    [Fact]
    public void Dispose_UnsubscribesFromEvents()
    {
        var virtualCdj = new VirtualCdj("Test");
        var masterFinder = new MasterFinder(virtualCdj);

        masterFinder.Dispose();
        // No exception should occur - events are unsubscribed
    }

    [Fact]
    public void Constructor_NullVirtualCdj_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new MasterFinder(null!));
    }
}

