using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ConnectionSettingsTests
{
    [TestMethod]
    public void Summarize_Reflects_Transport()
    {
        var tcp = new ConnectionSettings { ConnectionType = ConnectionType.TcpIp, Host = "10.0.0.5", Port = 1502 };
        Assert.AreEqual("TCP 10.0.0.5:1502", tcp.Summarize());

        var tls = new ConnectionSettings { ConnectionType = ConnectionType.TcpIpSecure, Host = "plc.local", Port = 802 };
        Assert.AreEqual("TCP/TLS plc.local:802", tls.Summarize());

        var rtu = new ConnectionSettings { ConnectionType = ConnectionType.SerialRtu, PortName = "COM3", BaudRate = 19200 };
        Assert.AreEqual("RTU COM3@19200 8N1", rtu.Summarize());
    }

    [TestMethod]
    public void Clone_Copies_Values_Independently()
    {
        var original = new ConnectionSettings { Host = "a", Port = 1 };
        var clone = original.Clone();
        clone.Host = "b";
        Assert.AreEqual("a", original.Host);
        Assert.AreEqual("b", clone.Host);
    }
}
