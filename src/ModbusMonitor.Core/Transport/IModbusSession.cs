using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Transport;

/// <summary>
/// Abstraction over a live Modbus master session for one connection.
/// </summary>
public interface IModbusSession : IAsyncDisposable
{
    bool IsConnected { get; }

    ConnectionSettings Settings { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);

    Task DisconnectAsync();

    Task<PollResult> ReadAsync(PollDefinition definition, CancellationToken cancellationToken = default);

    Task WriteSingleCoilAsync(byte slaveId, ushort address, bool value, CancellationToken cancellationToken = default);

    Task WriteSingleRegisterAsync(byte slaveId, ushort address, ushort value, CancellationToken cancellationToken = default);

    Task WriteMultipleCoilsAsync(byte slaveId, ushort address, bool[] values, CancellationToken cancellationToken = default);

    Task WriteMultipleRegistersAsync(byte slaveId, ushort address, ushort[] values, CancellationToken cancellationToken = default);
}
