using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class SerialPortGateTests
{
    [TestMethod]
    public void Second_Owner_Is_Rejected()
    {
        var port = $"COM-TEST-{Guid.NewGuid():N}";
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        using var lease = SerialPortGate.Acquire(port, first);
        try
        {
            SerialPortGate.Acquire(port, second);
            Assert.Fail("Expected InvalidOperationException");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "already in use");
            StringAssert.Contains(ex.Message, "session");
        }
    }

    [TestMethod]
    public void IsHeld_Is_False_When_Idle()
    {
        var port = $"COM-TEST-{Guid.NewGuid():N}";
        Assert.IsFalse(SerialPortGate.IsHeld(port));
    }

    [TestMethod]
    public void Port_Name_Is_Case_Insensitive()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var owner = Guid.NewGuid();
        using var lease = SerialPortGate.Acquire($"com-{suffix}", owner);
        Assert.IsTrue(SerialPortGate.IsHeld($"COM-{suffix}"));
    }

    [TestMethod]
    public void Release_Allows_Reuse()
    {
        var port = $"COM-TEST-{Guid.NewGuid():N}";
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var lease = SerialPortGate.Acquire(port, first);
        lease.Dispose();
        using var again = SerialPortGate.Acquire(port, second);
        Assert.IsTrue(SerialPortGate.IsHeld(port));
    }
}
