using System;
using Xunit;
using ProLink_NET.Core;
using ProLink_NET.Data;
using ProLink_NET.Models;

namespace ProLink_NET.Tests
{
    public class OnAirFinderTests
    {
        [Fact]
        public void IsOnAir_NoData_ReturnsFalse()
        {
            var virtualCdj = new Network.VirtualCdj("Test");
            var finder = new OnAirFinder(virtualCdj);

            Assert.False(finder.IsOnAir(1));
            Assert.False(finder.IsOnAir(2));

            finder.Dispose();
        }

        [Fact]
        public void GetAllOnAirStates_NoData_Empty()
        {
            var virtualCdj = new Network.VirtualCdj("Test");
            var finder = new OnAirFinder(virtualCdj);

            var states = finder.GetAllOnAirStates();
            Assert.Empty(states);

            finder.Dispose();
        }

        [Fact]
        public void Constructor_NullVirtualCdj_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new OnAirFinder(null!));
        }

        [Fact]
        public void Dispose_NoException()
        {
            var virtualCdj = new Network.VirtualCdj("Test");
            var finder = new OnAirFinder(virtualCdj);
            finder.Dispose();
            // No exception should occur
        }
    }

    public class TimeFinderTests
    {
        [Fact]
        public void GetPosition_NoData_ReturnsNull()
        {
            var virtualCdj = new Network.VirtualCdj("Test");
            var finder = new TimeFinder(virtualCdj);

            Assert.Null(finder.GetPosition(1));
            Assert.Null(finder.GetEstimatedTimeSeconds(1));

            finder.Dispose();
        }

        [Fact]
        public void GetAllPositions_NoData_Empty()
        {
            var virtualCdj = new Network.VirtualCdj("Test");
            var finder = new TimeFinder(virtualCdj);

            var positions = finder.GetAllPositions();
            Assert.Empty(positions);

            finder.Dispose();
        }

        [Fact]
        public void Constructor_NullVirtualCdj_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TimeFinder(null!));
        }
    }

    public class DeviceReferenceTests
    {
        [Fact]
        public void Construction_SetsProperties()
        {
            var r = new DeviceReference(3, "CDJ-2000");
            Assert.Equal(3, r.DeviceNumber);
            Assert.Equal("CDJ-2000", r.DeviceName);
        }

        [Fact]
        public void FromAnnouncement_CreatesReference()
        {
            var data = TestPacketBuilder.CreateKeepAlivePacket("CDJ-3000", 2);
            var ann = DeviceAnnouncement.Parse(data);
            Assert.NotNull(ann);

            var r = DeviceReference.FromAnnouncement(ann!);
            Assert.Equal(2, r.DeviceNumber);
            Assert.Equal("CDJ-3000", r.DeviceName);
        }

        [Fact]
        public void Equality_SameValues_AreEqual()
        {
            var r1 = new DeviceReference(1, "CDJ");
            var r2 = new DeviceReference(1, "CDJ");
            Assert.Equal(r1, r2);
        }

        [Fact]
        public void Equality_DifferentValues_AreNotEqual()
        {
            var r1 = new DeviceReference(1, "CDJ");
            var r2 = new DeviceReference(2, "CDJ");
            Assert.NotEqual(r1, r2);
        }

        [Fact]
        public void ToString_ContainsInfo()
        {
            var r = new DeviceReference(3, "XDJ-1000");
            Assert.Contains("3", r.ToString());
            Assert.Contains("XDJ-1000", r.ToString());
        }
    }

    public class DataReferenceTests
    {
        [Fact]
        public void Construction_SetsProperties()
        {
            var r = new DataReference(1, TrackSourceSlot.UsbSlot, 12345);
            Assert.Equal(1, r.PlayerNumber);
            Assert.Equal(TrackSourceSlot.UsbSlot, r.Slot);
            Assert.Equal(12345u, r.RekordboxId);
        }

        [Fact]
        public void Equality_SameValues_AreEqual()
        {
            var r1 = new DataReference(1, TrackSourceSlot.UsbSlot, 100);
            var r2 = new DataReference(1, TrackSourceSlot.UsbSlot, 100);
            Assert.Equal(r1, r2);
        }

        [Fact]
        public void Equality_DifferentValues_AreNotEqual()
        {
            var r1 = new DataReference(1, TrackSourceSlot.UsbSlot, 100);
            var r2 = new DataReference(1, TrackSourceSlot.UsbSlot, 200);
            Assert.NotEqual(r1, r2);
        }

        [Fact]
        public void ToString_ContainsInfo()
        {
            var r = new DataReference(2, TrackSourceSlot.SdSlot, 999);
            var str = r.ToString();
            Assert.Contains("2", str);
            Assert.Contains("999", str);
        }
    }

    public class LifecycleManagerTests
    {
        [Fact]
        public void Constructor_CreatesAllComponents()
        {
            var manager = new LifecycleManager("Test", 5);
            Assert.NotNull(manager.DeviceFinder);
            Assert.NotNull(manager.VirtualCdj);
            Assert.NotNull(manager.BeatFinder);
            Assert.NotNull(manager.MasterFinder);
            Assert.NotNull(manager.OnAirFinder);
            Assert.NotNull(manager.TimeFinder);
            Assert.False(manager.IsRunning);
            manager.Dispose();
        }

        [Fact]
        public void IsRunning_InitiallyFalse()
        {
            var manager = new LifecycleManager();
            Assert.False(manager.IsRunning);
            manager.Dispose();
        }
    }
}
