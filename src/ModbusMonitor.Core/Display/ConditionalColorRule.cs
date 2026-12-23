namespace ModbusMonitor.Core.Display;

/// <summary>
/// Applies a foreground color when the numeric value is within [Min, Max] (inclusive).
/// Null Min/Max mean unbounded on that side.
/// </summary>
public sealed class ConditionalColorRule
{
    public double? Min { get; set; }

    public double? Max { get; set; }

    /// <summary>CSS-like hex color, e.g. #B00020. Empty uses the theme text color.</summary>
    public string Foreground { get; set; } = string.Empty;
}
