using System.Globalization;

namespace ModbusMonitor.Core.Display;

public static class DisplayStyleResolver
{
    public const string DefaultForeground = "#1A1A1A";

    public static string ResolveLabel(
        double numericValue,
        string formattedValue,
        IEnumerable<ValueNameEntry>? names)
    {
        if (names is null)
        {
            return formattedValue;
        }

        foreach (var entry in names)
        {
            if (NearlyEqual(entry.Value, numericValue) && !string.IsNullOrWhiteSpace(entry.Name))
            {
                return entry.Name;
            }
        }

        return formattedValue;
    }

    public static string ResolveForeground(
        double numericValue,
        IEnumerable<ConditionalColorRule>? rules)
    {
        if (rules is null)
        {
            return DefaultForeground;
        }

        foreach (var rule in rules)
        {
            if (rule.Min is double min && numericValue < min)
            {
                continue;
            }

            if (rule.Max is double max && numericValue > max)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(rule.Foreground))
            {
                return rule.Foreground;
            }
        }

        return DefaultForeground;
    }

    public static bool TryParseNumeric(string display, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(display) || display is "-" or "—")
        {
            return false;
        }

        if (double.TryParse(display, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        if (display.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            ulong.TryParse(display.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex))
        {
            value = hex;
            return true;
        }

        if (display is "0" or "1" or "true" or "false" or "True" or "False")
        {
            value = display is "1" or "true" or "True" ? 1 : 0;
            return true;
        }

        return false;
    }

    private static bool NearlyEqual(double a, double b) =>
        Math.Abs(a - b) < 1e-9;
}
