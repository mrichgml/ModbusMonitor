using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Scanning;

public sealed class SlaveScanRequest
{
    public byte StartSlaveId { get; set; } = 1;

    public byte EndSlaveId { get; set; } = 10;

    public ModbusFunction Function { get; set; } = ModbusFunction.ReadHoldingRegisters;

    public ushort Address { get; set; }

    public ushort Quantity { get; set; } = 1;
}
