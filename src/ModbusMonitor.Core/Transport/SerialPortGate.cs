namespace ModbusMonitor.Core.Transport;

/// <summary>
/// Process-wide mutex so multiple documents do not open the same COM port concurrently.
/// </summary>
public static class SerialPortGate
{
    private static readonly object Sync = new();
    private static readonly Dictionary<string, Guid> Owners = new(StringComparer.OrdinalIgnoreCase);

    public static IDisposable Acquire(string portName, Guid ownerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(portName);
        var key = Normalize(portName);

        lock (Sync)
        {
            if (Owners.TryGetValue(key, out var existing) && existing != ownerId)
            {
                throw new InvalidOperationException(
                    $"Serial port {portName} is already in use by another document. Disconnect that tab first, or enable a shared connection later.");
            }

            Owners[key] = ownerId;
        }

        return new Lease(key, ownerId);
    }

    public static void Release(string portName, Guid ownerId)
    {
        var key = Normalize(portName);
        lock (Sync)
        {
            if (Owners.TryGetValue(key, out var existing) && existing == ownerId)
            {
                Owners.Remove(key);
            }
        }
    }

    public static bool IsHeld(string portName)
    {
        var key = Normalize(portName);
        lock (Sync)
        {
            return Owners.ContainsKey(key);
        }
    }

    private static string Normalize(string portName) => portName.Trim().ToUpperInvariant();

    private sealed class Lease(string key, Guid ownerId) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            lock (Sync)
            {
                if (Owners.TryGetValue(key, out var existing) && existing == ownerId)
                {
                    Owners.Remove(key);
                }
            }
        }
    }
}
