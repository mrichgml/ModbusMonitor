using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Charting;

namespace ModbusMonitor.App.ViewModels;

public partial class ChartSeriesOption : ObservableObject
{
    public ChartSeriesOption(string key, string title)
    {
        Key = key;
        Title = title;
    }

    public string Key { get; }

    public string Title { get; }

    [ObservableProperty] private bool _isSelected;
}

public partial class ChartViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly ChartSeriesSet _set = new();
    private readonly Dictionary<PollDocumentViewModel, EventHandler> _handlers = new();

    public ChartViewModel(MainViewModel main)
    {
        _main = main;
        RefreshOptions();
        foreach (var doc in _main.Documents)
        {
            Attach(doc);
        }

        _main.Documents.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is not null)
            {
                foreach (PollDocumentViewModel doc in e.NewItems)
                {
                    Attach(doc);
                }
            }

            if (e.OldItems is not null)
            {
                foreach (PollDocumentViewModel doc in e.OldItems)
                {
                    Detach(doc);
                }
            }

            RefreshOptions();
        };
    }

    public ObservableCollection<ChartSeriesOption> Options { get; } = [];

    public ChartSeriesSet SeriesSet => _set;

    [ObservableProperty] private string _statusText = "Select up to 12 series, then poll to trend.";

    [ObservableProperty] private int _revision;

    [ObservableProperty] private bool _isPaused;

    [ObservableProperty] private decimal _historyPoints = 500;

    public event EventHandler? CloseRequested;

    [RelayCommand]
    private void ApplySelection()
    {
        var selected = Options.Where(o => o.IsSelected).Take(ChartSeriesSet.MaxSeries).ToList();
        var keep = selected.Select(s => s.Key).ToHashSet();
        foreach (var existing in _set.Series.Where(s => !keep.Contains(s.Key)).ToList())
        {
            _set.Remove(existing.Key);
        }

        foreach (var option in selected)
        {
            _set.TryAdd(option.Key, option.Title, out _);
        }

        StatusText = $"{_set.Series.Count} series active (max {ChartSeriesSet.MaxSeries}).";
        Bump();
    }

    [RelayCommand]
    private void ClearSeries()
    {
        foreach (var series in _set.Series)
        {
            series.Clear();
        }

        Bump();
    }

    [RelayCommand]
    private void ApplyHistory()
    {
        var capacity = Math.Clamp((int)HistoryPoints, 50, 5000);
        HistoryPoints = capacity;
        _set.ResizeAll(capacity);
        StatusText = $"History capacity {capacity} points/series.";
        Bump();
    }

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;
        StatusText = IsPaused ? "Trending paused." : "Trending resumed.";
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    public void DisposeHandlers()
    {
        foreach (var doc in _handlers.Keys.ToList())
        {
            Detach(doc);
        }
    }

    private void RefreshOptions()
    {
        var previous = Options.Where(o => o.IsSelected).Select(o => o.Key).ToHashSet();
        Options.Clear();
        foreach (var doc in _main.Documents)
        {
            foreach (var cell in doc.Cells)
            {
                var key = $"{doc.DocumentNumber}:{cell.Address}";
                var title = string.IsNullOrWhiteSpace(cell.Name)
                    ? $"{doc.DocumentName} @{cell.Address}"
                    : $"{doc.DocumentName} {cell.Name}";
                var option = new ChartSeriesOption(key, title)
                {
                    IsSelected = previous.Contains(key) || _set.Series.Any(s => s.Key == key)
                };
                Options.Add(option);
            }
        }
    }

    private void Attach(PollDocumentViewModel document)
    {
        if (_handlers.ContainsKey(document))
        {
            return;
        }

        EventHandler handler = (_, _) => OnSamples(document);
        _handlers[document] = handler;
        document.SamplesUpdated += handler;
    }

    private void Detach(PollDocumentViewModel document)
    {
        if (_handlers.Remove(document, out var handler))
        {
            document.SamplesUpdated -= handler;
        }
    }

    private void OnSamples(PollDocumentViewModel document)
    {
        if (IsPaused || _set.Series.Count == 0)
        {
            return;
        }

        foreach (var cell in document.Cells)
        {
            var key = $"{document.DocumentNumber}:{cell.Address}";
            if (!_set.Series.Any(s => s.Key == key))
            {
                continue;
            }

            if (!TryParseValue(cell.DisplayValue, out var value))
            {
                continue;
            }

            _set.Append(key, value);
        }

        Dispatcher.UIThread.Post(Bump);
    }

    private void Bump()
    {
        Revision++;
        if (_set.Series.Count > 0)
        {
            StatusText = $"{_set.Series.Count} series · {_set.Series.Max(s => s.Count)} points";
        }
    }

    private static bool TryParseValue(string display, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(display) || display is "-" or "—")
        {
            return false;
        }

        if (double.TryParse(display, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        if (display.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            ulong.TryParse(display.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex))
        {
            value = hex;
            return true;
        }

        return false;
    }
}
