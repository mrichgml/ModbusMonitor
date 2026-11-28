using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

/// <summary>
/// Deterministic in-memory session for scanner unit tests.
/// </summary>
internal sealed class FakeModbusSession : IModbusSession
{
    private readonly HashSet<ushort> _goodAddresses;
    private readonly HashSet<byte> _goodSlaves;

    public FakeModbusSession(
        IEnumerable<ushort>? goodAddresses = null,
        IEnumerable<byte>? goodSlaves = null)
    {
        _goodAddresses = goodAddresses?.ToHashSet() ?? [0, 1, 2];
        _goodSlaves = goodSlaves?.ToHashSet() ?? [1, 3, 5];
        Settings = new ConnectionSettings();
    }

    public bool IsConnected { get; private set; } = true;

    public ConnectionSettings Settings { get; }

    public int ReadCount { get; private set; }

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

    public Task<PollResult> ReadAsync(PollDefinition definition, CancellationToken cancellationToken = default)
    {
        ReadCount++;
        cancellationToken.ThrowIfCancellationRequested();

        if (!_goodSlaves.Contains(definition.SlaveId))
        {
            return Task.FromResult(PollResult.Fail("Slave timeout", TimeSpan.FromMilliseconds(5)));
        }

        if (!_goodAddresses.Contains(definition.Address))
        {
            return Task.FromResult(PollResult.Fail("Illegal data address", TimeSpan.FromMilliseconds(3)));
        }

        if (definition.Function is ModbusFunction.ReadCoils or ModbusFunction.ReadDiscreteInputs)
        {
            var bits = Enumerable.Range(0, definition.Quantity).Select(i => i % 2 == 0).ToArray();
            return Task.FromResult(PollResult.Ok(bits, TimeSpan.FromMilliseconds(2)));
        }

        var regs = Enumerable.Range(0, definition.Quantity).Select(i => (ushort)(definition.Address + i)).ToArray();
        return Task.FromResult(PollResult.Ok(regs, TimeSpan.FromMilliseconds(2)));
    }

    public Task WriteSingleCoilAsync(byte slaveId, ushort address, bool value, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task WriteSingleRegisterAsync(byte slaveId, ushort address, ushort value, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task WriteMultipleCoilsAsync(byte slaveId, ushort address, bool[] values, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task WriteMultipleRegistersAsync(byte slaveId, ushort address, ushort[] values, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task MaskWriteRegisterAsync(byte slaveId, ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte slaveId,
        ushort readAddress,
        ushort readQuantity,
        ushort writeAddress,
        ushort[] writeValues,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Enumerable.Range(0, readQuantity).Select(i => (ushort)(readAddress + i)).ToArray());

    public Task<ushort> DiagnosticsAsync(byte slaveId, ushort subFunction, ushort data, CancellationToken cancellationToken = default) =>
        Task.FromResult(data);

    public Task<IReadOnlyList<string>> ReadDeviceIdentificationAsync(byte slaveId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(["VendorName=Fake", "ProductCode=MM"]);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
