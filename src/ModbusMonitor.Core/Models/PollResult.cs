namespace ModbusMonitor.Core.Models;

public sealed class PollResult
{
    public bool Success { get; init; }

    public string? ErrorMessage { get; init; }

    public ushort[] Registers { get; init; } = [];

    public bool[] Bits { get; init; } = [];

    public TimeSpan Duration { get; init; }

    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public static PollResult Ok(ushort[] registers, TimeSpan duration) => new()
    {
        Success = true,
        Registers = registers,
        Duration = duration
    };

    public static PollResult Ok(bool[] bits, TimeSpan duration) => new()
    {
        Success = true,
        Bits = bits,
        Duration = duration
    };

    public static PollResult Fail(string message, TimeSpan duration) => new()
    {
        Success = false,
        ErrorMessage = message,
        Duration = duration
    };
}
