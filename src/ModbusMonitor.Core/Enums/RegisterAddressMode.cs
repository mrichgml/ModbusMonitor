namespace ModbusMonitor.Core.Enums;

/// <summary>
/// How poll addresses map onto on-the-wire 16-bit Modbus registers.
/// </summary>
public enum RegisterAddressMode
{
    /// <summary>One logical address per 16-bit register (standard Modbus).</summary>
    Standard = 0,

    /// <summary>
    /// Enron/Daniel: each logical address is a 32-bit value (two consecutive
    /// 16-bit words). Quantity is the count of 32-bit values; the master reads
    /// Quantity×2 words.
    /// </summary>
    EnronDaniel = 1
}
