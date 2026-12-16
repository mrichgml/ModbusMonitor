using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ModbusExceptionFormatterTests
{
    [TestMethod]
    public void DescribeSlaveExceptionCode_Maps_Common_Codes()
    {
        Assert.AreEqual("Illegal function", ModbusExceptionFormatter.DescribeSlaveExceptionCode(1));
        Assert.AreEqual("Illegal data address", ModbusExceptionFormatter.DescribeSlaveExceptionCode(2));
        Assert.AreEqual("Illegal data value", ModbusExceptionFormatter.DescribeSlaveExceptionCode(3));
    }

    [TestMethod]
    public void Explains_A_Stale_Transaction_Id()
    {
        var text = ModbusExceptionFormatter.Format(
            new IOException("Response was not of expected transaction ID. Expected 112, received 107."));

        StringAssert.Contains(text, "Expected 112, received 107");
        StringAssert.Contains(text, "paused");
    }

    [TestMethod]
    public void Passes_Through_Ordinary_Messages()
    {
        Assert.AreEqual("timeout", ModbusExceptionFormatter.Format(new TimeoutException("timeout")));
    }

    [TestMethod]
    public void Formats_SlaveException_Via_Reflection_When_Available()
    {
        var slaveType = Type.GetType("NModbus.SlaveException, NModbus");
        var responseType = Type.GetType("NModbus.Message.SlaveExceptionResponse, NModbus");
        if (slaveType is null || responseType is null)
        {
            Assert.Inconclusive("NModbus SlaveException types not available.");
            return;
        }

        object? response = null;
        foreach (var ctor in responseType.GetConstructors(System.Reflection.BindingFlags.Instance |
                                                          System.Reflection.BindingFlags.Public |
                                                          System.Reflection.BindingFlags.NonPublic))
        {
            var ps = ctor.GetParameters();
            if (ps.Length == 3 &&
                ps[0].ParameterType == typeof(byte) &&
                ps[1].ParameterType == typeof(byte) &&
                ps[2].ParameterType == typeof(byte))
            {
                response = ctor.Invoke([(byte)1, (byte)0x83, (byte)2]);
                break;
            }
        }

        if (response is null)
        {
            Assert.Inconclusive("Could not construct SlaveExceptionResponse.");
            return;
        }

        object? ex = null;
        foreach (var ctor in slaveType.GetConstructors(System.Reflection.BindingFlags.Instance |
                                                       System.Reflection.BindingFlags.Public |
                                                       System.Reflection.BindingFlags.NonPublic))
        {
            var ps = ctor.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType.IsInstanceOfType(response))
            {
                ex = ctor.Invoke([response]);
                break;
            }
        }

        Assert.IsNotNull(ex);
        var text = ModbusExceptionFormatter.Format((Exception)ex!);
        Assert.AreEqual("Illegal data address", text);
    }
}
