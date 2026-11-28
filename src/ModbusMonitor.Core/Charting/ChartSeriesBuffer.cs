namespace ModbusMonitor.Core.Charting;

/// <summary>
/// Fixed-capacity ring of numeric samples for one chart series.
/// </summary>
public sealed class ChartSeriesBuffer
{
    private double[] _values;
    private int _count;
    private int _next;

    public ChartSeriesBuffer(string key, string title, int capacity = 500)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (capacity < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        Key = key;
        Title = title;
        _values = new double[capacity];
    }

    /// <summary>Replace ring capacity, keeping the newest samples.</summary>
    public void Resize(int capacity)
    {
        if (capacity < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        if (capacity == _values.Length)
        {
            return;
        }

        var snapshot = Snapshot();
        _values = new double[capacity];
        _count = 0;
        _next = 0;
        var start = Math.Max(0, snapshot.Length - capacity);
        for (var i = start; i < snapshot.Length; i++)
        {
            Add(snapshot[i]);
        }
    }

    public string Key { get; }

    public string Title { get; set; }

    public int Capacity => _values.Length;

    public double? Latest => _count == 0 ? null : Snapshot()[^1];

    public int Count => _count;

    public void Add(double value)
    {
        _values[_next] = value;
        _next = (_next + 1) % _values.Length;
        if (_count < _values.Length)
        {
            _count++;
        }
    }

    public void Clear()
    {
        _count = 0;
        _next = 0;
        Array.Clear(_values);
    }

    /// <summary>Oldest → newest snapshot.</summary>
    public double[] Snapshot()
    {
        if (_count == 0)
        {
            return [];
        }

        var result = new double[_count];
        var start = _count < _values.Length ? 0 : _next;
        for (var i = 0; i < _count; i++)
        {
            result[i] = _values[(start + i) % _values.Length];
        }

        return result;
    }

    public (double Min, double Max) Range()
    {
        if (_count == 0)
        {
            return (0, 1);
        }

        var min = double.MaxValue;
        var max = double.MinValue;
        var start = _count < _values.Length ? 0 : _next;
        for (var i = 0; i < _count; i++)
        {
            var v = _values[(start + i) % _values.Length];
            if (v < min)
            {
                min = v;
            }

            if (v > max)
            {
                max = v;
            }
        }

        if (Math.Abs(max - min) < 1e-9)
        {
            max = min + 1;
        }

        return (min, max);
    }
}

/// <summary>
/// Holds up to <see cref="MaxSeries"/> chart series buffers.
/// </summary>
public sealed class ChartSeriesSet
{
    public const int MaxSeries = 12;

    private readonly List<ChartSeriesBuffer> _series = [];

    public IReadOnlyList<ChartSeriesBuffer> Series => _series;

    public int DefaultCapacity { get; set; } = 500;

    public bool TryAdd(string key, string title, out ChartSeriesBuffer series) =>
        TryAdd(key, title, DefaultCapacity, out series);

    public bool TryAdd(string key, string title, int capacity, out ChartSeriesBuffer series)
    {
        var existing = _series.FirstOrDefault(s => s.Key == key);
        if (existing is not null)
        {
            series = existing;
            return true;
        }

        if (_series.Count >= MaxSeries)
        {
            series = null!;
            return false;
        }

        series = new ChartSeriesBuffer(key, title, capacity);
        _series.Add(series);
        return true;
    }

    public void ResizeAll(int capacity)
    {
        DefaultCapacity = capacity;
        foreach (var series in _series)
        {
            series.Resize(capacity);
        }
    }

    public bool Remove(string key) =>
        _series.RemoveAll(s => s.Key == key) > 0;

    public void Clear() => _series.Clear();

    public void Append(string key, double value)
    {
        var series = _series.FirstOrDefault(s => s.Key == key);
        series?.Add(value);
    }
}
