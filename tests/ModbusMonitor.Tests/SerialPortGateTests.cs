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
        catch (InvalidOperationException)
        {
            // expected
        }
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
