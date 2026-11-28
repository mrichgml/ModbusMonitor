using System.Buffers.Binary;
using System.Globalization;
using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Formatting;

/// <summary>
/// Formats Modbus register values into display strings (U16/S16/hex/float/…).
/// </summary>
public static class RegisterFormatter
{
    public static int RegistersRequired(DisplayFormat format) => format switch
    {
        DisplayFormat.Int32BigEndian or DisplayFormat.Int32LittleEndian
            or DisplayFormat.Int32BigEndianByteSwap or DisplayFormat.Int32LittleEndianByteSwap
            or DisplayFormat.UInt32BigEndian or DisplayFormat.UInt32LittleEndian
            or DisplayFormat.UInt32BigEndianByteSwap or DisplayFormat.UInt32LittleEndianByteSwap
            or DisplayFormat.Float32BigEndian or DisplayFormat.Float32LittleEndian
            or DisplayFormat.Float32BigEndianByteSwap or DisplayFormat.Float32LittleEndianByteSwap
            => 2,
        DisplayFormat.Int64BigEndian or DisplayFormat.Int64LittleEndian
            or DisplayFormat.UInt64BigEndian or DisplayFormat.UInt64LittleEndian
            or DisplayFormat.Double64BigEndian or DisplayFormat.Double64LittleEndian
            => 4,
        _ => 1
    };

    public static string Format(
        ReadOnlySpan<ushort> registers,
        int index,
        DisplayFormat format,
        bool bitValue = false,
        double scale = 1.0,
        double offset = 0.0)
    {
        if (format == DisplayFormat.Boolean)
        {
            return bitValue ? "1" : "0";
        }

        var needed = RegistersRequired(format);
        if (index < 0 || index + needed > registers.Length)
        {
            return "—";
        }

        var text = format switch
        {
            DisplayFormat.Unsigned16 => registers[index].ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Signed16 => ((short)registers[index]).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Hex16 => registers[index].ToString("X4", CultureInfo.InvariantCulture),
            DisplayFormat.Binary16 => Convert.ToString(registers[index], 2).PadLeft(16, '0'),
            DisplayFormat.AsciiHex => ToAsciiHex(registers[index]),
            DisplayFormat.Int32BigEndian => FormatInt32(registers, index, WordOrder.BigEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Int32LittleEndian => FormatInt32(registers, index, WordOrder.LittleEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Int32BigEndianByteSwap => FormatInt32(registers, index, WordOrder.BigEndianByteSwap).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Int32LittleEndianByteSwap => FormatInt32(registers, index, WordOrder.LittleEndianByteSwap).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt32BigEndian => FormatUInt32(registers, index, WordOrder.BigEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt32LittleEndian => FormatUInt32(registers, index, WordOrder.LittleEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt32BigEndianByteSwap => FormatUInt32(registers, index, WordOrder.BigEndianByteSwap).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt32LittleEndianByteSwap => FormatUInt32(registers, index, WordOrder.LittleEndianByteSwap).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Float32BigEndian => FormatFloat32(registers, index, WordOrder.BigEndian).ToString("G9", CultureInfo.InvariantCulture),
            DisplayFormat.Float32LittleEndian => FormatFloat32(registers, index, WordOrder.LittleEndian).ToString("G9", CultureInfo.InvariantCulture),
            DisplayFormat.Float32BigEndianByteSwap => FormatFloat32(registers, index, WordOrder.BigEndianByteSwap).ToString("G9", CultureInfo.InvariantCulture),
            DisplayFormat.Float32LittleEndianByteSwap => FormatFloat32(registers, index, WordOrder.LittleEndianByteSwap).ToString("G9", CultureInfo.InvariantCulture),
            DisplayFormat.Int64BigEndian => FormatInt64(registers, index, WordOrder.BigEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Int64LittleEndian => FormatInt64(registers, index, WordOrder.LittleEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt64BigEndian => FormatUInt64(registers, index, WordOrder.BigEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.UInt64LittleEndian => FormatUInt64(registers, index, WordOrder.LittleEndian).ToString(CultureInfo.InvariantCulture),
            DisplayFormat.Double64BigEndian => FormatDouble64(registers, index, WordOrder.BigEndian).ToString("G17", CultureInfo.InvariantCulture),
            DisplayFormat.Double64LittleEndian => FormatDouble64(registers, index, WordOrder.LittleEndian).ToString("G17", CultureInfo.InvariantCulture),
            _ => registers[index].ToString(CultureInfo.InvariantCulture)
        };

        if (Math.Abs(scale - 1.0) > double.Epsilon || Math.Abs(offset) > double.Epsilon)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var numeric))
            {
                return (numeric * scale + offset).ToString("G9", CultureInfo.InvariantCulture);
            }
        }

        return text;
    }

    public static bool TryParseWriteValue(string text, DisplayFormat format, out ushort[] registers)
    {
        registers = [];
        text = text.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        switch (format)
        {
            case DisplayFormat.Boolean:
                if (text is "1" or "true" or "True" or "ON" or "on")
                {
                    registers = [1];
                    return true;
                }

                if (text is "0" or "false" or "False" or "OFF" or "off")
                {
                    registers = [0];
                    return true;
                }

                return false;

            case DisplayFormat.Unsigned16:
            case DisplayFormat.Hex16:
            case DisplayFormat.Binary16:
            case DisplayFormat.AsciiHex:
                if (TryParseUInt16(text, format, out var u16))
                {
                    registers = [u16];
                    return true;
                }

                return false;

            case DisplayFormat.Signed16:
                if (short.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s16))
                {
                    registers = [(ushort)s16];
                    return true;
                }

                return false;

            case DisplayFormat.Float32BigEndian:
                return TryEncodeFloat32(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.Float32LittleEndian:
                return TryEncodeFloat32(text, WordOrder.LittleEndian, out registers);
            case DisplayFormat.Float32BigEndianByteSwap:
                return TryEncodeFloat32(text, WordOrder.BigEndianByteSwap, out registers);
            case DisplayFormat.Float32LittleEndianByteSwap:
                return TryEncodeFloat32(text, WordOrder.LittleEndianByteSwap, out registers);

            case DisplayFormat.Int32BigEndian:
                return TryEncodeInt32(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.Int32LittleEndian:
                return TryEncodeInt32(text, WordOrder.LittleEndian, out registers);
            case DisplayFormat.Int32BigEndianByteSwap:
                return TryEncodeInt32(text, WordOrder.BigEndianByteSwap, out registers);
            case DisplayFormat.Int32LittleEndianByteSwap:
                return TryEncodeInt32(text, WordOrder.LittleEndianByteSwap, out registers);
            case DisplayFormat.UInt32BigEndian:
                return TryEncodeUInt32(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.UInt32LittleEndian:
                return TryEncodeUInt32(text, WordOrder.LittleEndian, out registers);
            case DisplayFormat.UInt32BigEndianByteSwap:
                return TryEncodeUInt32(text, WordOrder.BigEndianByteSwap, out registers);
            case DisplayFormat.UInt32LittleEndianByteSwap:
                return TryEncodeUInt32(text, WordOrder.LittleEndianByteSwap, out registers);
            case DisplayFormat.Int64BigEndian:
                return TryEncodeInt64(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.Int64LittleEndian:
                return TryEncodeInt64(text, WordOrder.LittleEndian, out registers);
            case DisplayFormat.UInt64BigEndian:
                return TryEncodeUInt64(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.UInt64LittleEndian:
                return TryEncodeUInt64(text, WordOrder.LittleEndian, out registers);
            case DisplayFormat.Double64BigEndian:
                return TryEncodeDouble64(text, WordOrder.BigEndian, out registers);
            case DisplayFormat.Double64LittleEndian:
                return TryEncodeDouble64(text, WordOrder.LittleEndian, out registers);

            default:
                if (ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var raw))
                {
                    registers = [raw];
                    return true;
                }

                return false;
        }
    }

    private static bool TryParseUInt16(string text, DisplayFormat format, out ushort value)
    {
        if (format == DisplayFormat.Hex16 || text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text.Replace("0x", "", StringComparison.OrdinalIgnoreCase);
            return ushort.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        if (format == DisplayFormat.Binary16)
        {
            try
            {
                value = Convert.ToUInt16(text, 2);
                return true;
            }
            catch
            {
                value = 0;
                return false;
            }
        }

        return ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static string ToAsciiHex(ushort value)
    {
        var hi = (char)(value >> 8);
        var lo = (char)(value & 0xFF);
        static char Safe(char c) => c is >= ' ' and <= '~' ? c : '.';
        return $"{Safe(hi)}{Safe(lo)} ({value:X4})";
    }

    private static byte[] ToBytes(ReadOnlySpan<ushort> registers, int index, int wordCount, WordOrder order)
    {
        Span<byte> raw = stackalloc byte[wordCount * 2];
        for (var i = 0; i < wordCount; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(raw[(i * 2)..], registers[index + i]);
        }

        return ApplyWordOrder(raw, order);
    }

    private static byte[] ApplyWordOrder(ReadOnlySpan<byte> bigEndianWords, WordOrder order)
    {
        var bytes = bigEndianWords.ToArray();
        return order switch
        {
            WordOrder.BigEndian => bytes,
            WordOrder.LittleEndian => ReverseWords(bytes),
            WordOrder.BigEndianByteSwap => SwapBytesInWords(bytes),
            WordOrder.LittleEndianByteSwap => SwapBytesInWords(ReverseWords(bytes)),
            _ => bytes
        };
    }

    private static byte[] ReverseWords(byte[] bytes)
    {
        var result = new byte[bytes.Length];
        for (var i = 0; i < bytes.Length; i += 2)
        {
            var src = bytes.Length - 2 - i;
            result[i] = bytes[src];
            result[i + 1] = bytes[src + 1];
        }

        return result;
    }

    private static byte[] SwapBytesInWords(byte[] bytes)
    {
        var result = (byte[])bytes.Clone();
        for (var i = 0; i < result.Length; i += 2)
        {
            (result[i], result[i + 1]) = (result[i + 1], result[i]);
        }

        return result;
    }

    private static ushort[] FromBytes(byte[] bytes, WordOrder order)
    {
        var ordered = order switch
        {
            WordOrder.BigEndian => bytes,
            WordOrder.LittleEndian => ReverseWords(bytes),
            WordOrder.BigEndianByteSwap => SwapBytesInWords(bytes),
            WordOrder.LittleEndianByteSwap => ReverseWords(SwapBytesInWords(bytes)),
            _ => bytes
        };

        var registers = new ushort[ordered.Length / 2];
        for (var i = 0; i < registers.Length; i++)
        {
            registers[i] = BinaryPrimitives.ReadUInt16BigEndian(ordered.AsSpan(i * 2, 2));
        }

        return registers;
    }

    private static int FormatInt32(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadInt32BigEndian(ToBytes(registers, index, 2, order));

    private static uint FormatUInt32(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadUInt32BigEndian(ToBytes(registers, index, 2, order));

    private static float FormatFloat32(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadSingleBigEndian(ToBytes(registers, index, 2, order));

    private static long FormatInt64(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadInt64BigEndian(ToBytes(registers, index, 4, order));

    private static ulong FormatUInt64(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadUInt64BigEndian(ToBytes(registers, index, 4, order));

    private static double FormatDouble64(ReadOnlySpan<ushort> registers, int index, WordOrder order) =>
        BinaryPrimitives.ReadDoubleBigEndian(ToBytes(registers, index, 4, order));

    private static bool TryEncodeFloat32(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteSingleBigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }

    private static bool TryEncodeInt32(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }

    private static bool TryEncodeUInt32(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }

    private static bool TryEncodeInt64(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }

    private static bool TryEncodeUInt64(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }

    private static bool TryEncodeDouble64(string text, WordOrder order, out ushort[] registers)
    {
        registers = [];
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(bytes, value);
        registers = FromBytes(bytes.ToArray(), order);
        return true;
    }
}
