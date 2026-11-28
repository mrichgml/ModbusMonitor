using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Scanning;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ModbusScannerTests
{
    [TestMethod]
    public async Task AddressScan_Reports_Ok_And_Fail()
    {
        var session = new FakeModbusSession(goodAddresses: [1, 2], goodSlaves: [1]);
        var scanner = new ModbusScanner();
        var hits = await scanner.ScanAddressesAsync(session, new AddressScanRequest
        {
            SlaveId = 1,
            Function = ModbusFunction.ReadHoldingRegisters,
            StartAddress = 0,
            EndAddress = 3,
            QuantityPerRead = 1
        });

        Assert.AreEqual(4, hits.Count);
        Assert.IsFalse(hits[0].Success);
        Assert.IsTrue(hits[1].Success);
        Assert.IsTrue(hits[2].Success);
        Assert.IsFalse(hits[3].Success);
        StringAssert.Contains(hits[1].ValueText, "0001");
    }

    [TestMethod]
    public async Task SlaveScan_Finds_Responding_Ids()
    {
        var session = new FakeModbusSession(goodAddresses: [0], goodSlaves: [1, 4]);
        var scanner = new ModbusScanner();
        var hits = await scanner.ScanSlavesAsync(session, new SlaveScanRequest
        {
            StartSlaveId = 1,
            EndSlaveId = 5,
            Function = ModbusFunction.ReadHoldingRegisters,
            Address = 0,
            Quantity = 1
        });

        Assert.AreEqual(5, hits.Count);
        Assert.IsTrue(hits.Single(h => h.SlaveId == 1).Success);
        Assert.IsFalse(hits.Single(h => h.SlaveId == 2).Success);
        Assert.IsTrue(hits.Single(h => h.SlaveId == 4).Success);
    }

    [TestMethod]
    public async Task AddressScan_Invokes_Progress_For_Each_Address()
    {
        var session = new FakeModbusSession(goodAddresses: [0], goodSlaves: [1]);
        var scanner = new ModbusScanner();
        var reported = new List<AddressScanHit>();

        var hits = await scanner.ScanAddressesAsync(
            session,
            new AddressScanRequest { SlaveId = 1, StartAddress = 0, EndAddress = 2 },
            new SynchronousProgress<AddressScanHit>(reported.Add));

        Assert.AreEqual(3, hits.Count);
        Assert.AreEqual(3, reported.Count);
    }

    private sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }

    [TestMethod]
    public async Task Rejects_Non_Read_Function()
    {
        var session = new FakeModbusSession();
        var scanner = new ModbusScanner();
        try
        {
            await scanner.ScanAddressesAsync(session, new AddressScanRequest
            {
                Function = ModbusFunction.WriteSingleRegister,
                StartAddress = 0,
                EndAddress = 1
            });
            Assert.Fail("Expected ArgumentException");
        }
        catch (ArgumentException)
        {
            // expected
        }
    }
}
