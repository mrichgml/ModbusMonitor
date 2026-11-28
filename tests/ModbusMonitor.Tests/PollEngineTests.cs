using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class PollEngineTests
{
    [TestMethod]
    public void Configure_Builds_Cells_For_Quantity()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { DisplayName = "fake" },
            new PollDefinition { Address = 10, Quantity = 5, Function = ModbusFunction.ReadHoldingRegisters });

        Assert.AreEqual(5, engine.Cells.Count);
        Assert.AreEqual((ushort)10, engine.Cells[0].Address);
        Assert.AreEqual((ushort)14, engine.Cells[4].Address);
    }

    private sealed class FakeSessionFactory : IModbusSessionFactory
    {
        public IModbusSession Create(ConnectionSettings settings) => new FakeSession(settings);
    }

    private sealed class FakeSession : IModbusSession
    {
        public FakeSession(ConnectionSettings settings) => Settings = settings;

        public bool IsConnected { get; private set; }

        public ConnectionSettings Settings { get; }

        public Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task DisconnectAsync()
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task<PollResult> ReadAsync(PollDefinition definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(PollResult.Ok(Enumerable.Range(0, definition.Quantity).Select(i => (ushort)i).ToArray(), TimeSpan.FromMilliseconds(1)));

        public Task WriteSingleCoilAsync(byte slaveId, ushort address, bool value, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task WriteSingleRegisterAsync(byte slaveId, ushort address, ushort value, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task WriteMultipleCoilsAsync(byte slaveId, ushort address, bool[] values, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task WriteMultipleRegistersAsync(byte slaveId, ushort address, ushort[] values, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
