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

    public string Format { get; init; } = string.Empty;
}
