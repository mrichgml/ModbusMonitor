using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Scanning;

public sealed class AddressScanRequest
{
    public byte SlaveId { get; set; } = 1;

    public ModbusFunction Function { get; set; } = ModbusFunction.ReadHoldingRegisters;

    public ushort StartAddress { get; set; }

    /// <summary>Inclusive end address.</summary>
    public ushort EndAddress { get; set; } = 10;

    public ushort QuantityPerRead { get; set; } = 1;
}
