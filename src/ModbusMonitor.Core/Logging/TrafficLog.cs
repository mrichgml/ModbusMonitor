using System.Collections.ObjectModel;
using System.Text;

namespace ModbusMonitor.Core.Logging;

/// <summary>
/// Ring-buffered communication traffic log shared across windows,
/// with optional append-to-file recording.
/// </summary>
public sealed class TrafficLog : IDisposable
{
    private readonly object _sync = new();
    private readonly int _capacity;
    private StreamWriter? _recordingWriter;
    private bool _disposed;

    public TrafficLog(int capacity = 500)
    {
        _capacity = Math.Max(50, capacity);
    }

    public ObservableCollection<TrafficEntry> Entries { get; } = [];

    public bool IsRecording { get; private set; }

    public string? RecordingPath { get; private set; }

    public event EventHandler? Changed;

    public event EventHandler? RecordingStateChanged;

    public void Add(TrafficEntry entry)
    {
        lock (_sync)
        {
            Entries.Insert(0, entry);
            while (Entries.Count > _capacity)
            {
                Entries.RemoveAt(Entries.Count - 1);
            }

            if (_recordingWriter is not null)
            {
                _recordingWriter.WriteLine(FormatLogLine(entry));
                _recordingWriter.Flush();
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

    /// <summary>
    /// Begin appending traffic lines to <paramref name="path"/>.
    /// Stops any previous recording first.
    /// </summary>
    public void StartRecording(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        lock (_sync)
        {
            StopRecordingCore();

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            _recordingWriter = new StreamWriter(
                new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read),
                Encoding.UTF8)
            {
                AutoFlush = true
            };
            _recordingWriter.WriteLine($"# Modbus Monitor traffic log started {DateTimeOffset.Now:O}");
            IsRecording = true;
            RecordingPath = path;
        }

        RecordingStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void StopRecording()
    {
        lock (_sync)
        {
            StopRecordingCore();
        }

        RecordingStateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Write the current in-memory ring buffer to a file (newest first).</summary>
    public void SaveSnapshot(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        List<TrafficEntry> snapshot;
        lock (_sync)
        {
            snapshot = Entries.ToList();
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
        writer.WriteLine($"# Modbus Monitor traffic snapshot {DateTimeOffset.Now:O}");
        foreach (var entry in snapshot)
        {
            writer.WriteLine(FormatLogLine(entry));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_sync)
        {
            StopRecordingCore();
            _disposed = true;
        }
    }

    private void StopRecordingCore()
    {
        if (_recordingWriter is null)
        {
            IsRecording = false;
            RecordingPath = null;
            return;
        }

        try
        {
            _recordingWriter.WriteLine($"# Modbus Monitor traffic log stopped {DateTimeOffset.Now:O}");
            _recordingWriter.Dispose();
        }
        catch
        {
            // Best-effort close.
        }

        _recordingWriter = null;
        IsRecording = false;
        RecordingPath = null;
    }

    private static string FormatLogLine(TrafficEntry entry) =>
        $"{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff}\t{entry.Direction}\t{entry.Connection}\t{TrafficEntry.Flatten(entry.Message)}";
}
