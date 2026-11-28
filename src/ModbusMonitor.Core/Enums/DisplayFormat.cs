namespace ModbusMonitor.Core.Enums;

/// <summary>
/// How a register (or multi-register value) is shown in the grid.
/// </summary>
public enum DisplayFormat
{
    Unsigned16,
    Signed16,
    Hex16,
    Binary16,
    AsciiHex,
    Int32BigEndian,
    Int32LittleEndian,
    Int32BigEndianByteSwap,
    Int32LittleEndianByteSwap,
    UInt32BigEndian,
    UInt32LittleEndian,
    UInt32BigEndianByteSwap,
    UInt32LittleEndianByteSwap,
    Float32BigEndian,
    Float32LittleEndian,
    Float32BigEndianByteSwap,
    Float32LittleEndianByteSwap,
    Int64BigEndian,
    Int64LittleEndian,
    UInt64BigEndian,
    UInt64LittleEndian,
    Double64BigEndian,
    Double64LittleEndian,
    Boolean
}
