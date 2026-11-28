namespace ModbusMonitor.Core.Scanning;

public sealed class AddressScanHit
{
    public ushort Address { get; init; }

    public bool Success { get; init; }

    public string ValueText { get; init; } = string.Empty;

    public string? Error { get; init; }

    public TimeSpan Duration { get; init; }

    public string Status => Success ? "OK" : "Fail";
}
