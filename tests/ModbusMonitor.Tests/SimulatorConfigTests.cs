using ModbusMonitor.Simulator.Core;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class SimulatorConfigTests
{
    [TestMethod]
    public void Default_Port_Is_502()
    {
        Assert.AreEqual(502, new SimulatorConfig().Port);
    }

    [TestMethod]
    public void Clone_Copies_Table_Seeds_And_Transport()
    {
        var original = new SimulatorConfig
        {
            Transport = SimulatorTransport.Udp,
            ListenAddress = "127.0.0.1",
            Port = 5502,
            UnitId = 9,
            HoldingRegisterCount = 12,
            InitialHoldingRegisters = [1, 2, 3]
        };

        var clone = original.Clone();

        Assert.AreNotSame(original, clone);
        Assert.AreEqual(SimulatorTransport.Udp, clone.Transport);
        Assert.AreEqual("127.0.0.1", clone.ListenAddress);
        Assert.AreEqual(5502, clone.Port);
        Assert.AreEqual((byte)9, clone.UnitId);
        CollectionAssert.AreEqual(new ushort[] { 1, 2, 3 }, clone.InitialHoldingRegisters);
    }

    [TestMethod]
    public void ConfigStore_RoundTrips_Json()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-sim-{Guid.NewGuid():N}.json");
        var store = new SimulatorConfigStore(path);
        var config = new SimulatorConfig
        {
            Transport = SimulatorTransport.Tcp,
            Port = 1502,
            InitialCoils = [true, false, true]
        };

        store.Save(config);
        var loaded = store.TryLoad();

        Assert.IsNotNull(loaded);
        Assert.AreEqual(SimulatorTransport.Tcp, loaded!.Transport);
        Assert.AreEqual(1502, loaded.Port);
        CollectionAssert.AreEqual(new[] { true, false, true }, loaded.InitialCoils);
    }
}