using System.Collections.ObjectModel;

namespace ModbusMonitor.Core.Logging;

/// <summary>
/// Ring-buffered communication traffic log shared across windows.
/// </summary>
public sealed class TrafficLog
{
    private readonly object _sync = new();
    private readonly int _capacity;

    public TrafficLog(int capacity = 500)
    {
        _capacity = Math.Max(50, capacity);
    }

    public ObservableCollection<TrafficEntry> Entries { get; } = [];

    public event EventHandler? Changed;

    public void Add(TrafficEntry entry)
    {
        lock (_sync)
        {
            Entries.Insert(0, entry);
            while (Entries.Count > _capacity)
            {
                Entries.RemoveAt(Entries.Count - 1);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        lock (_sync)
        {
            Entries.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
