using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Formatting;

public static class DisplayFormatNames
{
    public static string Abbreviate(DisplayFormat format) => format switch
    {
        DisplayFormat.Unsigned16 => "U16",
        DisplayFormat.Signed16 => "S16",
        DisplayFormat.Hex16 => "Hex",
        DisplayFormat.Binary16 => "Bin",
        DisplayFormat.AsciiHex => "Asc",
        DisplayFormat.Int32BigEndian => "I32 BE",
        DisplayFormat.Int32LittleEndian => "I32 LE",
        DisplayFormat.Int32BigEndianByteSwap => "I32 BE↔",
        DisplayFormat.Int32LittleEndianByteSwap => "I32 LE↔",
        DisplayFormat.UInt32BigEndian => "U32 BE",
        DisplayFormat.UInt32LittleEndian => "U32 LE",
        DisplayFormat.UInt32BigEndianByteSwap => "U32 BE↔",
        DisplayFormat.UInt32LittleEndianByteSwap => "U32 LE↔",
        DisplayFormat.Float32BigEndian => "F32 BE",
        DisplayFormat.Float32LittleEndian => "F32 LE",
        DisplayFormat.Float32BigEndianByteSwap => "F32 BE↔",
        DisplayFormat.Float32LittleEndianByteSwap => "F32 LE↔",
        DisplayFormat.Int64BigEndian => "I64 BE",
        DisplayFormat.Int64LittleEndian => "I64 LE",
        DisplayFormat.UInt64BigEndian => "U64 BE",
        DisplayFormat.UInt64LittleEndian => "U64 LE",
        DisplayFormat.Double64BigEndian => "F64 BE",
        DisplayFormat.Double64LittleEndian => "F64 LE",
        DisplayFormat.Boolean => "Bool",
        _ => format.ToString()
    };
}
