using ModbusMonitor.Core.Display;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Formatting;

/// <summary>
/// Paints polled register cells so a multi-word format is one value:
/// the head cell shows it, and the following cells in the group stay blank.
/// </summary>
public static class RegisterGroupDisplay
{
    public static void Apply(
        IReadOnlyList<RegisterCell> cells,
        ReadOnlySpan<ushort> wireRegisters,
        int registerStride,
        IReadOnlyList<ValueNameEntry> valueNames,
        IReadOnlyList<ConditionalColorRule> colorRules,
        DateTimeOffset timestamp)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var stride = Math.Max(1, registerStride);
        var formats = new DisplayFormat[cells.Count];
        for (var i = 0; i < cells.Count; i++)
        {
            formats[i] = cells[i].Format;
            var wireIndex = i * stride;
            if (wireIndex < wireRegisters.Length)
            {
                cells[i].RawValue = wireRegisters[wireIndex];
            }

            cells[i].IsGroupContinuation = false;
            cells[i].HasError = false;
            cells[i].LastUpdated = timestamp;
        }

        foreach (var span in RegisterGroupLayout.Build(formats, stride))
        {
            var head = cells[span.HeadIndex];
            var formatted = RegisterFormatter.Format(
                wireRegisters,
                span.WireIndex,
                head.Format,
                scale: head.Scale,
                offset: head.Offset);
            head.FormattedValue = formatted;
            var numeric = double.TryParse(formatted, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : head.RawValue;
            head.DisplayValue = DisplayStyleResolver.ResolveLabel(numeric, formatted, valueNames);
            head.ForegroundHex = DisplayStyleResolver.ResolveForeground(numeric, colorRules);

            for (var offset = 1; offset < span.CellCount; offset++)
            {
                var member = cells[span.HeadIndex + offset];
                member.IsGroupContinuation = true;
                member.FormattedValue = string.Empty;
                member.DisplayValue = string.Empty;
                member.ForegroundHex = head.ForegroundHex;
            }
        }
    }
}
