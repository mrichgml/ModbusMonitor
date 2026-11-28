namespace ModbusMonitor.Simulator.Core.Patterns;

/// <summary>Fixed-capacity ring buffer for simulator graph series.</summary>
public sealed class SeriesRingBuffer
{
    private readonly double[] _values;
    private int _count;
    private int _next;

    public SeriesRingBuffer(string key, string title, int capacity = 240)
    {
        Key = key;
        Title = title;
        _values = new double[Math.Max(2, capacity)];
    }

    public string Key { get; }
    public string Title { get; set; }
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
            min = Math.Min(min, v);
            max = Math.Max(max, v);
        }

        if (Math.Abs(max - min) < 1e-9)
        {
            max = min + 1;
        }

        return (min, max);
    }
}
