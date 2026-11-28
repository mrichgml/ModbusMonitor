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

    public double Scale { get; set; } = 1.0;

    public double Offset { get; set; }

    public string DisplayValue { get; set; } = "—";

    /// <summary>Resolved foreground hex for conditional colors.</summary>
    public string ForegroundHex { get; set; } = "#1A1A1A";

    public bool HasError { get; set; }

    public DateTimeOffset? LastUpdated { get; set; }
}
