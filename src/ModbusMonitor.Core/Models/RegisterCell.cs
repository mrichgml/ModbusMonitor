using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Models;

/// <summary>
/// One displayed cell in a poll window grid.
/// </summary>
public sealed class RegisterCell
{
    public int Index { get; init; }

    public ushort Address { get; init; }

    public string Name { get; set; } = string.Empty;

    public ushort RawValue { get; set; }

    public bool BoolValue { get; set; }

    public DisplayFormat Format { get; set; } = DisplayFormat.Unsigned16;

    /// <summary>
    /// True when an earlier cell's multi-word format already covers this register.
    /// The value is shown on the group head only.
    /// </summary>
    public bool IsGroupContinuation { get; set; }

    public double Scale { get; set; } = 1.0;

    public double Offset { get; set; }

    public string DisplayValue { get; set; } = "—";

    /// <summary>
    /// Formatted numeric/text before value-name labels (e.g. "0" not "Off").
    /// Used to pre-fill write dialogs and numeric loggers.
    /// </summary>
    public string FormattedValue { get; set; } = "—";

    /// <summary>Resolved foreground hex for conditional colors. Empty uses the theme text color.</summary>
    public string ForegroundHex { get; set; } = string.Empty;

    /// <summary>
    /// Optional row/register highlight (empty = default grid background).
    /// Independent of value-based <see cref="ForegroundHex"/> rules.
    /// </summary>
    public string BackgroundHex { get; set; } = string.Empty;

    /// <summary>
    /// Value to watch for, compared with the displayed reading. Empty means no watch.
    /// A match pauses polling; the watch stays set.
    /// </summary>
    public string WatchValue { get; set; } = string.Empty;

    public bool HasError { get; set; }

    public DateTimeOffset? LastUpdated { get; set; }
}
