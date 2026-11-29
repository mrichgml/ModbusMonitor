namespace ModbusMonitor.Core.Logging;

public sealed class TrafficEntry
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string Direction { get; init; } = "TX";

    public string Connection { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public bool IsError { get; init; }

    public override string ToString() =>
        $"{Timestamp:HH:mm:ss.fff} [{Direction}] {Connection}: {Flatten(Message)}";

    /// <summary>Single-line form for UI and file logs (no embedded newlines).</summary>
    public static string Flatten(string? text) =>
        string.IsNullOrEmpty(text)
            ? string.Empty
            : text.Replace("\r\n", " ", StringComparison.Ordinal)
                .Replace('\n', ' ')
                .Replace('\r', ' ');
}
