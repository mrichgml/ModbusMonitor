using NModbus;

namespace ModbusMonitor.Core.Transport;

/// <summary>
/// Turns NModbus exceptions into short operator-facing messages.
/// </summary>
public static class ModbusExceptionFormatter
{
    public static string Format(Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);

        if (ex is SlaveException slave)
        {
            var codeText = DescribeSlaveExceptionCode(slave.SlaveExceptionCode);
            if (string.IsNullOrWhiteSpace(slave.Message) ||
                slave.Message.StartsWith("Exception of type", StringComparison.Ordinal))
            {
                return codeText;
            }

            return $"{codeText}: {slave.Message}";
        }

        if (ex.InnerException is SlaveException inner)
        {
            return Format(inner);
        }

        if (!string.IsNullOrWhiteSpace(ex.Message) &&
            ex.Message.Contains("expected transaction ID", StringComparison.OrdinalIgnoreCase))
        {
            return ex.Message +
                   " The server answered an older request, which happens when it was paused. Polling skips those replies and waits for the current one.";
        }

        return string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
    }

    public static string DescribeSlaveExceptionCode(byte code) => code switch
    {
        1 => "Illegal function",
        2 => "Illegal data address",
        3 => "Illegal data value",
        4 => "Slave device failure",
        5 => "Acknowledge",
        6 => "Slave device busy",
        8 => "Memory parity error",
        10 => "Gateway path unavailable",
        11 => "Gateway target failed to respond",
        _ => $"Slave exception code {code}"
    };
}
