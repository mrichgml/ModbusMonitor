using ModbusMonitor.Simulator.Core;
using NModbus.Data;

namespace ModbusMonitor.Tests;

/// <summary>
/// In-process Modbus/TCP slave bound to loopback for integration tests.
/// </summary>
internal sealed class LoopbackModbusSlave : IAsyncDisposable
{
    private readonly ModbusSimulatorHost _host;

    private LoopbackModbusSlave(ModbusSimulatorHost host)
    {
        _host = host;
        Port = host.BoundPort ?? throw new InvalidOperationException("Expected bound TCP port.");
    }

    public int Port { get; }

    public SlaveDataStore DataStore => _host.DataStore;

    public static LoopbackModbusSlave Start(byte unitId = 1)
    {
        var host = new ModbusSimulatorHost();
        var config = new SimulatorConfig
        {
            Transport = SimulatorTransport.Tcp,
            ListenAddress = "127.0.0.1",
            Port = 0,
            UnitId = unitId,
            HoldingRegisterCount = 5,
            InputRegisterCount = 3,
            CoilCount = 4,
            DiscreteInputCount = 0
        };

        host.StartAsync(config).GetAwaiter().GetResult();
        var slave = new LoopbackModbusSlave(host);
        slave.DataStore.HoldingRegisters.WritePoints(0, [100, 200, 300, 400, 500]);
        slave.DataStore.InputRegisters.WritePoints(0, [11, 22, 33]);
        slave.DataStore.CoilDiscretes.WritePoints(0, [true, false, true, false]);
        return slave;
    }

    public async ValueTask DisposeAsync() => await _host.DisposeAsync().ConfigureAwait(false);
}