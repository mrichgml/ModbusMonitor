using System.Globalization;
using System.Text;

namespace ModbusMonitor.Core.Logging;

/// <summary>
/// Append-only CSV logger for polled register samples.
/// </summary>
public sealed class DataLogger : IDisposable
{
    private readonly object _sync = new();
    private StreamWriter? _writer;

    public bool IsLogging { get; private set; }

    public string? Path { get; private set; }

    public long RowsWritten { get; private set; }

    public event EventHandler? StateChanged;

    public void Start(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        lock (_sync)
        {
            StopCore();

            var directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var exists = File.Exists(path) && new FileInfo(path).Length > 0;
            _writer = new StreamWriter(
                new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read),
                Encoding.UTF8)
            {
                AutoFlush = true
            };

            if (!exists)
            {
                _writer.WriteLine("Timestamp,Document,Connection,SlaveId,Address,Name,Value,Format");
            }

            IsLogging = true;
            Path = path;
            RowsWritten = 0;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Append(IEnumerable<DataLogSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        lock (_sync)
        {
            if (_writer is null)
            {
                return;
            }

            foreach (var sample in samples)
            {
                _writer.WriteLine(string.Join(',',
                    Escape(sample.Timestamp.ToString("o", CultureInfo.InvariantCulture)),
                    Escape(sample.Document),
                    Escape(sample.Connection),
                    sample.SlaveId.ToString(CultureInfo.InvariantCulture),
                    sample.Address.ToString(CultureInfo.InvariantCulture),
                    Escape(sample.Name),
                    Escape(sample.DisplayValue),
                    Escape(sample.Format)));
                RowsWritten++;
            }
        }
    }

    public void Stop()
    {
        lock (_sync)
        {
            StopCore();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => Stop();

    private void StopCore()
    {
        if (_writer is null)
        {
            IsLogging = false;
            Path = null;
            return;
        }

        try
        {
            _writer.Dispose();
        }
        catch
        {
            // best effort
        }

        _writer = null;
        IsLogging = false;
        Path = null;
    }

    public static string Escape(string? value)
    {
        value ??= string.Empty;
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
