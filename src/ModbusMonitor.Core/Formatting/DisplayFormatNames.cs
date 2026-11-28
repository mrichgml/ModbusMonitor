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

    public static string Title(DisplayFormat format) => format switch
    {
        DisplayFormat.Unsigned16 => "Unsigned 16",
        DisplayFormat.Signed16 => "Signed 16",
        DisplayFormat.Hex16 => "Hex 16",
        DisplayFormat.Binary16 => "Binary 16",
        DisplayFormat.AsciiHex => "ASCII / Hex",
        DisplayFormat.Int32BigEndian => "Int32 big-endian",
        DisplayFormat.Int32LittleEndian => "Int32 little-endian",
        DisplayFormat.Int32BigEndianByteSwap => "Int32 BE byte-swap",
        DisplayFormat.Int32LittleEndianByteSwap => "Int32 LE byte-swap",
        DisplayFormat.UInt32BigEndian => "UInt32 big-endian",
        DisplayFormat.UInt32LittleEndian => "UInt32 little-endian",
        DisplayFormat.UInt32BigEndianByteSwap => "UInt32 BE byte-swap",
        DisplayFormat.UInt32LittleEndianByteSwap => "UInt32 LE byte-swap",
        DisplayFormat.Float32BigEndian => "Float32 big-endian",
        DisplayFormat.Float32LittleEndian => "Float32 little-endian",
        DisplayFormat.Float32BigEndianByteSwap => "Float32 BE byte-swap",
        DisplayFormat.Float32LittleEndianByteSwap => "Float32 LE byte-swap",
        DisplayFormat.Int64BigEndian => "Int64 big-endian",
        DisplayFormat.Int64LittleEndian => "Int64 little-endian",
        DisplayFormat.UInt64BigEndian => "UInt64 big-endian",
        DisplayFormat.UInt64LittleEndian => "UInt64 little-endian",
        DisplayFormat.Double64BigEndian => "Double64 big-endian",
        DisplayFormat.Double64LittleEndian => "Double64 little-endian",
        DisplayFormat.Boolean => "Boolean",
        _ => format.ToString()
    };

    public static IReadOnlyList<DisplayFormat> AllNonBoolean { get; } =
        Enum.GetValues<DisplayFormat>().Where(f => f != DisplayFormat.Boolean).ToArray();
}
