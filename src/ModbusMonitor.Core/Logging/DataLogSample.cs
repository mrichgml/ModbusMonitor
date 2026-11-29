namespace ModbusMonitor.Core.Logging;

public sealed class DataLogSample
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string Document { get; init; } = string.Empty;

    public string Connection { get; init; } = string.Empty;

    public byte SlaveId { get; init; }

    public ushort Address { get; init; }

    public string Name { get; init; } = string.Empty;

    public string DisplayValue { get; init; } = string.Empty;

    /// <summary>Formatted numeric/text before value-name labels, when available.</summary>
    public string FormattedValue { get; init; } = string.Empty;

    /// <summary>Parsed numeric for Excel/typed sinks; null when value is non-numeric.</summary>
    public double? NumericValue { get; init; }

    public string Format { get; init; } = string.Empty;
}
