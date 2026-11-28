using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Simulator.Core;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class ModbusSimulatorHostTests
{
    [TestMethod]
    public async Task Host_Serves_Holding_Registers_On_Ephemeral_Tcp()
    {
        await using var host = new ModbusSimulatorHost();
        var config = new SimulatorConfig
        {
            Transport = SimulatorTransport.Tcp,
            ListenAddress = "127.0.0.1",
            Port = 0,
            UnitId = 1,
            HoldingRegisterCount = 3,
            InitialHoldingRegisters = [10, 20, 30]
        };

        await host.StartAsync(config);

        Assert.IsTrue(host.IsRunning);
        Assert.IsNotNull(host.BoundPort);

        var traffic = new TrafficLog();
        await using var session = new NModbusSession(new ConnectionSettings
        {
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = host.BoundPort!.Value
        }, traffic);

        await session.ConnectAsync();
        var result = await session.ReadAsync(new PollDefinition
        {
            SlaveId = 1,
            Address = 0,
            Quantity = 3,
            Function = ModbusFunction.ReadHoldingRegisters
        });

        Assert.IsTrue(result.Success, result.ErrorMessage);
        CollectionAssert.AreEqual(new ushort[] { 10, 20, 30 }, result.Registers);
    }

    [TestMethod]
    public async Task Host_Applies_Master_Write_To_DataStore()
    {
        await using var host = new ModbusSimulatorHost();
        await host.StartAsync(new SimulatorConfig
        {
            Transport = SimulatorTransport.Tcp,
            ListenAddress = "127.0.0.1",
            Port = 0,
            HoldingRegisterCount = 4
        });

        var traffic = new TrafficLog();
        await using var session = new NModbusSession(new ConnectionSettings
        {
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = host.BoundPort!.Value
        }, traffic);

        await session.ConnectAsync();
        await session.WriteSingleRegisterAsync(1, 2, 4242);

        Assert.AreEqual((ushort)4242, host.DataStore.HoldingRegisters.ReadPoints(2, 1)[0]);
    }
}