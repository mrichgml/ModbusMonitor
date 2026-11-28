using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class LoopbackIntegrationTests
{
    [TestMethod]
    public async Task Session_Reads_Holding_Registers_Over_Loopback_Tcp()
    {
        await using var slave = LoopbackModbusSlave.Start();
        var traffic = new TrafficLog();
        await using var session = new NModbusSession(new ConnectionSettings
        {
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = slave.Port,
            ConnectTimeoutMs = 2000,
            ResponseTimeoutMs = 2000
        }, traffic);

        await session.ConnectAsync();
        Assert.IsTrue(session.IsConnected);

        var result = await session.ReadAsync(new PollDefinition
        {
            SlaveId = 1,
            Address = 0,
            Quantity = 5,
            Function = ModbusFunction.ReadHoldingRegisters
        });

        Assert.IsTrue(result.Success, result.ErrorMessage);
        CollectionAssert.AreEqual(new ushort[] { 100, 200, 300, 400, 500 }, result.Registers);
    }

    [TestMethod]
    public async Task Session_Writes_Then_Reads_Holding_Register()
    {
        await using var slave = LoopbackModbusSlave.Start();
        var traffic = new TrafficLog();
        await using var session = new NModbusSession(new ConnectionSettings
        {
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = slave.Port
        }, traffic);

        await session.ConnectAsync();
        await session.WriteSingleRegisterAsync(1, 2, 777);
        var result = await session.ReadAsync(new PollDefinition
        {
            SlaveId = 1,
            Address = 2,
            Quantity = 1,
            Function = ModbusFunction.ReadHoldingRegisters
        });

        Assert.IsTrue(result.Success, result.ErrorMessage);
        Assert.AreEqual((ushort)777, result.Registers[0]);
        Assert.AreEqual((ushort)777, slave.DataStore.HoldingRegisters.ReadPoints(2, 1)[0]);
    }

    [TestMethod]
    public async Task PollEngine_Updates_Cells_From_Loopback_Slave()
    {
        await using var slave = LoopbackModbusSlave.Start();
        var traffic = new TrafficLog();
        var engine = new PollEngine(new ModbusSessionFactory(traffic));
        engine.Configure(
            new ConnectionSettings
            {
                ConnectionType = ConnectionType.TcpIp,
                Host = "127.0.0.1",
                Port = slave.Port
            },
            new PollDefinition
            {
                SlaveId = 1,
                Address = 0,
                Quantity = 3,
                Function = ModbusFunction.ReadHoldingRegisters,
                PollingEnabled = false,
                ScanRateMs = 100
            });

        await engine.ConnectAsync();
        await engine.PollOnceAsync();

        Assert.AreEqual(3, engine.Cells.Count);
        Assert.AreEqual((ushort)100, engine.Cells[0].RawValue);
        Assert.AreEqual((ushort)200, engine.Cells[1].RawValue);
        Assert.AreEqual((ushort)300, engine.Cells[2].RawValue);

        await engine.DisconnectAsync();
        await engine.DisposeAsync();
    }

    [TestMethod]
    public async Task Session_Reads_Coils_Over_Loopback_Tcp()
    {
        await using var slave = LoopbackModbusSlave.Start();
        var traffic = new TrafficLog();
        await using var session = new NModbusSession(new ConnectionSettings
        {
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = slave.Port
        }, traffic);

        await session.ConnectAsync();
        var result = await session.ReadAsync(new PollDefinition
        {
            SlaveId = 1,
            Address = 0,
            Quantity = 4,
            Function = ModbusFunction.ReadCoils
        });

        Assert.IsTrue(result.Success, result.ErrorMessage);
        CollectionAssert.AreEqual(new[] { true, false, true, false }, result.Bits);
    }
}
