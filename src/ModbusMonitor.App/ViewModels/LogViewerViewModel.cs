using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Logging;

namespace ModbusMonitor.App.ViewModels;

public sealed class TrafficReviewRow
{
    public required string Timestamp { get; init; }
    public required string Direction { get; init; }
    public required string Connection { get; init; }
    public required string Message { get; init; }
    public bool IsError { get; init; }
}

public sealed class DataReviewRow
{
    public required string Timestamp { get; init; }
    public required string Document { get; init; }
    public required string Connection { get; init; }
    public required string SlaveId { get; init; }
    public required string Address { get; init; }
    public required string Name { get; init; }
    public required string Value { get; init; }
    public required string Format { get; init; }
}

public partial class LogViewerViewModel : ViewModelBase
{
    private readonly MainViewModel? _main;
    private IReadOnlyList<TrafficReviewRow> _allTraffic = [];
    private IReadOnlyList<DataReviewRow> _allData = [];
    private string _statusSuffix = string.Empty;
    private int _totalRows;

    public LogViewerViewModel(MainViewModel? main = null)
    {
        _main = main;
    }

    [ObservableProperty] private string _filePath = string.Empty;
    [ObservableProperty] private string _filter = string.Empty;
    [ObservableProperty] private string _statusText = "Open a traffic .log or a data CSV/Excel file.";
    [ObservableProperty] private string _kindLabel = "No file";
    [ObservableProperty] private bool _isTraffic;
    [ObservableProperty] private bool _isData;
    [ObservableProperty] private bool _showPlaceholder = true;
    [ObservableProperty] private IReadOnlyList<TrafficReviewRow> _visibleTraffic = [];
    [ObservableProperty] private IReadOnlyList<DataReviewRow> _visibleData = [];

    public bool CanOpenLastTraffic => !string.IsNullOrWhiteSpace(_main?.LastTrafficFilePath);

    public bool CanOpenLastData => !string.IsNullOrWhiteSpace(_main?.LastDataLogPath);

    public string LastTrafficHint =>
        string.IsNullOrWhiteSpace(_main?.LastTrafficFilePath)
            ? "No traffic file yet"
            : System.IO.Path.GetFileName(_main.LastTrafficFilePath);

    public string LastDataHint =>
        string.IsNullOrWhiteSpace(_main?.LastDataLogPath)
            ? "No data log yet"
            : System.IO.Path.GetFileName(_main.LastDataLogPath);

    public void LoadPath(string path)
    {
        var file = RecordFileLoader.Load(path);
        FilePath = file.Path;

        if (file.Error is not null)
        {
            KindLabel = "Error";
            IsTraffic = false;
            IsData = false;
            ShowPlaceholder = true;
            _allTraffic = [];
            _allData = [];
            VisibleTraffic = [];
            VisibleData = [];
            StatusText = file.Error;
            return;
        }

        KindLabel = file.Kind switch
        {
            RecordFileKind.Traffic => "Traffic recording",
            RecordFileKind.DataCsv => "Data log (CSV)",
            RecordFileKind.DataExcel => "Data log (Excel)",
            _ => "Unknown"
        };

        IsTraffic = file.IsTraffic;
        IsData = file.IsData;
        ShowPlaceholder = !file.IsTraffic && !file.IsData;
        _allTraffic = file.Traffic.Select(ToRow).ToList();
        _allData = file.Samples.Select(ToRow).ToList();
        _totalRows = file.TotalRead;
        var extra = file.Truncated ? $" Truncated after {RecordFileLoader.DefaultMaxRows:N0} rows." : string.Empty;
        var notes = file.Notes.Count > 0 ? $"  {file.Notes[0].TrimStart('#', ' ')}" : string.Empty;
        _statusSuffix = $" · {System.IO.Path.GetFileName(file.Path)}.{extra}{notes}";
        ApplyFilter();
    }

    [RelayCommand]
    private void Reload()
    {
        if (!string.IsNullOrWhiteSpace(FilePath))
        {
            LoadPath(FilePath);
        }
    }

    [RelayCommand]
    private void OpenLastTraffic()
    {
        if (!string.IsNullOrWhiteSpace(_main?.LastTrafficFilePath))
        {
            LoadPath(_main.LastTrafficFilePath);
        }
    }

    [RelayCommand]
    private void OpenLastData()
    {
        if (!string.IsNullOrWhiteSpace(_main?.LastDataLogPath))
        {
            LoadPath(_main.LastDataLogPath);
        }
    }

    partial void OnFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        var needle = Filter.Trim();
        if (string.IsNullOrEmpty(needle))
        {
            VisibleTraffic = _allTraffic;
            VisibleData = _allData;
        }
        else
        {
            VisibleTraffic = _allTraffic.Where(r => Matches(r, needle)).ToList();
            VisibleData = _allData.Where(r => Matches(r, needle)).ToList();
        }

        if (string.IsNullOrEmpty(_statusSuffix) && _totalRows == 0)
        {
            return;
        }

        var shown = IsTraffic ? VisibleTraffic.Count : VisibleData.Count;
        StatusText = shown == _totalRows
            ? $"{_totalRows:N0} rows{_statusSuffix}"
            : $"{shown:N0} of {_totalRows:N0} rows{_statusSuffix}";
    }

    private static bool Matches(TrafficReviewRow row, string needle) =>
        Contains(row.Timestamp, needle) ||
        Contains(row.Direction, needle) ||
        Contains(row.Connection, needle) ||
        Contains(row.Message, needle);

    private static bool Matches(DataReviewRow row, string needle) =>
        Contains(row.Timestamp, needle) ||
        Contains(row.Document, needle) ||
        Contains(row.Connection, needle) ||
        Contains(row.SlaveId, needle) ||
        Contains(row.Address, needle) ||
        Contains(row.Name, needle) ||
        Contains(row.Value, needle) ||
        Contains(row.Format, needle);

    private static bool Contains(string value, string needle) =>
        value.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private static TrafficReviewRow ToRow(TrafficEntry entry) => new()
    {
        Timestamp = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
        Direction = entry.Direction,
        Connection = entry.Connection,
        Message = entry.Message,
        IsError = entry.IsError
    };

    private static DataReviewRow ToRow(DataLogSample sample) => new()
    {
        Timestamp = sample.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
        Document = sample.Document,
        Connection = sample.Connection,
        SlaveId = sample.SlaveId.ToString(),
        Address = sample.Address.ToString(),
        Name = sample.Name,
        Value = sample.DisplayValue,
        Format = sample.Format
    };
}
