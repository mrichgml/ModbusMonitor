using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Formatting;

/// <summary>
/// One displayed value. Multi-word formats (32-bit = 2 cells, 64-bit = 4 cells)
/// consume the following cells so they act as a single register group.
/// </summary>
public readonly record struct RegisterGroupSpan(int HeadIndex, int CellCount, int WireIndex, int WireCount)
{
    public bool Contains(int cellIndex) =>
        cellIndex >= HeadIndex && cellIndex < HeadIndex + CellCount;
}

public static class RegisterGroupLayout
{
    /// <summary>How many grid cells a format occupies at the given wire stride (1, or 2 for Enron/Daniel).</summary>
    public static int CellCountFor(DisplayFormat format, int registerStride)
    {
        var stride = Math.Max(1, registerStride);
        var words = RegisterFormatter.RegistersRequired(format);
        return Math.Max(1, (words + stride - 1) / stride);
    }

    public static IReadOnlyList<RegisterGroupSpan> Build(IReadOnlyList<DisplayFormat> formats, int registerStride)
    {
        ArgumentNullException.ThrowIfNull(formats);
        var stride = Math.Max(1, registerStride);
        var spans = new List<RegisterGroupSpan>();
        var index = 0;
        while (index < formats.Count)
        {
            var wanted = CellCountFor(formats[index], stride);
            var count = index + wanted <= formats.Count ? wanted : 1;
            spans.Add(new RegisterGroupSpan(index, count, index * stride, count * stride));
            index += count;
        }

        return spans;
    }

    public static int HeadIndex(IReadOnlyList<DisplayFormat> formats, int cellIndex, int registerStride)
    {
        if (formats.Count == 0)
        {
            return 0;
        }

        var index = Math.Clamp(cellIndex, 0, formats.Count - 1);
        foreach (var span in Build(formats, registerStride))
        {
            if (span.Contains(index))
            {
                return span.HeadIndex;
            }
        }

        return index;
    }
}
