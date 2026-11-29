using ModbusMonitor.Simulator.Core;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class SimulatorBindConflictTests
{
    [TestMethod]
    public void Same_Tcp_Wildcard_And_Port_Conflicts()
    {
        var a = Tcp("0.0.0.0", 502);
        var b = Tcp("0.0.0.0", 502);
        StringAssert.Contains(SimulatorBindConflict.Describe(a, b), "already bound");
    }

    [TestMethod]
    public void Wildcard_Overlaps_Specific_Address_Same_Port()
    {
        var wildcard = Tcp("0.0.0.0", 502);
        var specific = Tcp("127.0.0.1", 502);
        Assert.IsNotNull(SimulatorBindConflict.Describe(wildcard, specific));
        Assert.IsNotNull(SimulatorBindConflict.Describe(specific, wildcard));
    }

    [TestMethod]
    public void Localhost_Overlaps_Loopback()
    {
        var a = Tcp("localhost", 1502);
        var b = Tcp("127.0.0.1", 1502);
        Assert.IsNotNull(SimulatorBindConflict.Describe(a, b));
    }

    [TestMethod]
    public void Different_Tcp_Ports_Do_Not_Conflict()
    {
        var a = Tcp("0.0.0.0", 502);
        var b = Tcp("0.0.0.0", 503);
        Assert.IsNull(SimulatorBindConflict.Describe(a, b));
    }

    [TestMethod]
    public void Distinct_Unicast_Addresses_Same_Port_Do_Not_Conflict()
    {
        var a = Tcp("192.168.1.10", 502);
        var b = Tcp("10.0.0.8", 502);
        Assert.IsNull(SimulatorBindConflict.Describe(a, b));
    }

    [TestMethod]
    public void Tcp_And_Udp_Same_Port_And_Address_Conflict()
    {
        var tcp = Tcp("0.0.0.0", 502);
        var udp = new SimulatorConfig
        {
            Transport = SimulatorTransport.Udp,
            ListenAddress = "127.0.0.1",
            Port = 502
        };
        Assert.IsNotNull(SimulatorBindConflict.Describe(tcp, udp));
    }

    [TestMethod]
    public void Same_Serial_Port_Conflicts()
    {
        var a = Serial("com1");
        var b = Serial("COM1");
        StringAssert.Contains(SimulatorBindConflict.Describe(a, b), "COM1");
    }

    [TestMethod]
    public void Different_Serial_Ports_Do_Not_Conflict()
    {
        Assert.IsNull(SimulatorBindConflict.Describe(Serial("COM1"), Serial("COM2")));
    }

    [TestMethod]
    public void Serial_Does_Not_Conflict_With_Tcp()
    {
        Assert.IsNull(SimulatorBindConflict.Describe(Serial("COM1"), Tcp("0.0.0.0", 502)));
    }

    [TestMethod]
    public void Same_UnitId_On_Different_Ports_Is_Allowed()
    {
        var a = Tcp("0.0.0.0", 502);
        a.UnitId = 1;
        var b = Tcp("0.0.0.0", 503);
        b.UnitId = 1;
        Assert.IsNull(SimulatorBindConflict.Describe(a, b));
    }

    [TestMethod]
    public void Ephemeral_Port_Does_Not_PreConflict()
    {
        var a = Tcp("0.0.0.0", 0);
        var b = Tcp("0.0.0.0", 0);
        Assert.IsNull(SimulatorBindConflict.Describe(a, b));
    }

    [TestMethod]
    public void DescribeAgainst_Returns_First_Hit()
    {
        var candidate = Tcp("127.0.0.1", 502);
        var others = new[] { Tcp("10.0.0.1", 1502), Tcp("0.0.0.0", 502) };
        Assert.IsNotNull(SimulatorBindConflict.DescribeAgainst(candidate, others));
    }

    [TestMethod]
    public void SuggestListenPort_Skips_Used()
    {
        Assert.AreEqual(504, SimulatorBindConflict.SuggestListenPort(502, [502, 503]));
        Assert.AreEqual(502, SimulatorBindConflict.SuggestListenPort(502, [1502]));
    }

    [TestMethod]
    public void DescribeAgainst_Empty_Occupied_Is_Free()
    {
        Assert.IsNull(SimulatorBindConflict.DescribeAgainst(Tcp("0.0.0.0", 502), []));
    }

    private static SimulatorConfig Tcp(string address, int port) => new()
    {
        Transport = SimulatorTransport.Tcp,
        ListenAddress = address,
        Port = port,
        UnitId = 1
    };

    private static SimulatorConfig Serial(string name) => new()
    {
        Transport = SimulatorTransport.SerialRtu,
        SerialPortName = name
    };
}
