using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Core.Scanning;

/// <summary>
/// Address and slave ID probing using an already-connected Modbus session.
/// </summary>
public sealed class ModbusScanner
{
    public async Task<IReadOnlyList<AddressScanHit>> ScanAddressesAsync(
        IModbusSession session,
        AddressScanRequest request,
        IProgress<AddressScanHit>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(request);
        EnsureReadFunction(request.Function);

        if (request.QuantityPerRead < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Quantity per read must be at least 1.");
        }

        if (request.EndAddress < request.StartAddress)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "End address must be >= start address.");
        }

        var hits = new List<AddressScanHit>();
        for (var address = (int)request.StartAddress; address <= request.EndAddress; address++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var definition = new PollDefinition
            {
                SlaveId = request.SlaveId,
                Function = request.Function,
                Address = (ushort)address,
                Quantity = request.QuantityPerRead
            };

            var hit = await ProbeAddressAsync(session, definition, cancellationToken).ConfigureAwait(false);
            hits.Add(hit);
            progress?.Report(hit);
        }

        return hits;
    }

    public async Task<IReadOnlyList<SlaveScanHit>> ScanSlavesAsync(
        IModbusSession session,
        SlaveScanRequest request,
        IProgress<SlaveScanHit>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(request);
        EnsureReadFunction(request.Function);

        if (request.Quantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Quantity must be at least 1.");
        }

        if (request.EndSlaveId < request.StartSlaveId)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "End slave ID must be >= start slave ID.");
        }

        var hits = new List<SlaveScanHit>();
        for (var slave = (int)request.StartSlaveId; slave <= request.EndSlaveId; slave++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var definition = new PollDefinition
            {
                SlaveId = (byte)slave,
                Function = request.Function,
                Address = request.Address,
                Quantity = request.Quantity
            };

            var hit = await ProbeSlaveAsync(session, definition, cancellationToken).ConfigureAwait(false);
            hits.Add(hit);
            progress?.Report(hit);
        }

        return hits;
    }

    private static async Task<AddressScanHit> ProbeAddressAsync(
        IModbusSession session,
        PollDefinition definition,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await session.ReadAsync(definition, cancellationToken).ConfigureAwait(false);
            if (result.Success)
            {
                return new AddressScanHit
                {
                    Address = definition.Address,
                    Success = true,
                    ValueText = FormatValues(definition, result),
                    Duration = result.Duration
                };
            }

            return new AddressScanHit
            {
                Address = definition.Address,
                Success = false,
                Error = result.ErrorMessage ?? "Read failed",
                Duration = result.Duration
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new AddressScanHit
            {
                Address = definition.Address,
                Success = false,
                Error = ex.Message
            };
        }
    }

    private static async Task<SlaveScanHit> ProbeSlaveAsync(
        IModbusSession session,
        PollDefinition definition,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await session.ReadAsync(definition, cancellationToken).ConfigureAwait(false);
            if (result.Success)
            {
                return new SlaveScanHit
                {
                    SlaveId = definition.SlaveId,
                    Success = true,
                    ValueText = FormatValues(definition, result),
                    Duration = result.Duration
                };
            }

            return new SlaveScanHit
            {
                SlaveId = definition.SlaveId,
                Success = false,
                Error = result.ErrorMessage ?? "No response",
                Duration = result.Duration
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new SlaveScanHit
            {
                SlaveId = definition.SlaveId,
                Success = false,
                Error = ex.Message
            };
        }
    }

    private static string FormatValues(PollDefinition definition, PollResult result)
    {
        if (definition.IsCoilOrDiscrete)
        {
            return string.Join(",", result.Bits.Select(b => b ? "1" : "0"));
        }

        return string.Join(",", result.Registers.Select(r => r.ToString("X4")));
    }

    private static void EnsureReadFunction(ModbusFunction function)
    {
        if (function is not (ModbusFunction.ReadCoils
            or ModbusFunction.ReadDiscreteInputs
            or ModbusFunction.ReadHoldingRegisters
            or ModbusFunction.ReadInputRegisters))
        {
            throw new ArgumentException($"Function {function} is not a read function.", nameof(function));
        }
    }
}
