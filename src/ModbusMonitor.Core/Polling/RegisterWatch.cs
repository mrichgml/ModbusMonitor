using System.Globalization;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Polling;

/// <summary>
/// Compares a cell's latest reading with the watch text stored on that cell.
/// </summary>
public static class RegisterWatch
{
    public static IReadOnlyList<RegisterWatchMatch> Find(IReadOnlyList<RegisterCell> cells)
    {
        var hits = new List<RegisterWatchMatch>();
        foreach (var cell in cells)
        {
            if (!Matches(cell))
            {
                continue;
            }

            var shown = IsPlaceholder(cell.DisplayValue) ? cell.FormattedValue : cell.DisplayValue;
            hits.Add(new RegisterWatchMatch
            {
                Address = cell.Address,
                Name = cell.Name ?? string.Empty,
                DisplayValue = shown.Trim(),
                WatchValue = cell.WatchValue.Trim()
            });
        }

        return hits;
    }

    public static bool Matches(RegisterCell cell)
    {
        var watch = cell.WatchValue?.Trim() ?? string.Empty;
        if (watch.Length == 0 || IsPlaceholder(watch) || cell.IsGroupContinuation)
        {
            return false;
        }

        if (IsPlaceholder(cell.FormattedValue) && IsPlaceholder(cell.DisplayValue))
        {
            return false;
        }

        if (SameText(cell.DisplayValue, watch) || SameText(cell.FormattedValue, watch))
        {
            return true;
        }

        if (!IsPlaceholder(cell.FormattedValue) &&
            RegisterFormatter.TryParseWriteValue(watch, cell.Format, out var expected) &&
            RegisterFormatter.TryParseWriteValue(cell.FormattedValue, cell.Format, out var actual) &&
            expected.AsSpan().SequenceEqual(actual))
        {
            return true;
        }

        return AllowsNumericCompare(cell.Format) &&
               TryNumber(watch, out var want) &&
               TryNumber(cell.FormattedValue, out var got) &&
               Nearly(want, got);
    }

    private static bool AllowsNumericCompare(DisplayFormat format) => format switch
    {
        DisplayFormat.Hex16 or DisplayFormat.Binary16 or DisplayFormat.AsciiHex or DisplayFormat.Boolean => false,
        _ => true
    };

    private static bool SameText(string? actual, string watch) =>
        !IsPlaceholder(actual) &&
        actual!.Trim().Equals(watch, StringComparison.OrdinalIgnoreCase);

    private static bool IsPlaceholder(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim() is "—" or "-";

    private static bool TryNumber(string? text, out double value)
    {
        value = 0;
        if (IsPlaceholder(text))
        {
            return false;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
               double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    private static bool Nearly(double left, double right)
    {
        var scale = Math.Max(1.0, Math.Max(Math.Abs(left), Math.Abs(right)));
        return Math.Abs(left - right) <= 1e-6 * scale;
    }
}

public sealed class RegisterWatchMatch
{
    public ushort Address { get; init; }

    public string Name { get; init; } = string.Empty;

    public string DisplayValue { get; init; } = string.Empty;

    public string WatchValue { get; init; } = string.Empty;
}

public sealed class RegisterWatchHit : EventArgs
{
    public IReadOnlyList<RegisterWatchMatch> Matches { get; init; } = [];

    /// <summary>True when the poll loop stopped because of this match. The session stays open.</summary>
    public bool StoppedPolling { get; init; }
}
