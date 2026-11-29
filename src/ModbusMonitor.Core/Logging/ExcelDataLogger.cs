using System.Globalization;
using ClosedXML.Excel;

namespace ModbusMonitor.Core.Logging;

/// <summary>
/// Append-style Excel (.xlsx) logger for polled register samples.
/// </summary>
public sealed class ExcelDataLogger : IDisposable
{
    private readonly object _sync = new();
    private XLWorkbook? _workbook;
    private IXLWorksheet? _sheet;
    private int _nextRow = 2;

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

            if (File.Exists(path))
            {
                _workbook = new XLWorkbook(path);
                _sheet = _workbook.Worksheets.First();
                _nextRow = _sheet.LastRowUsed()?.RowNumber() + 1 ?? 2;
            }
            else
            {
                _workbook = new XLWorkbook();
                _sheet = _workbook.AddWorksheet("Data");
                _sheet.Cell(1, 1).Value = "Timestamp";
                _sheet.Cell(1, 2).Value = "Document";
                _sheet.Cell(1, 3).Value = "Connection";
                _sheet.Cell(1, 4).Value = "SlaveId";
                _sheet.Cell(1, 5).Value = "Address";
                _sheet.Cell(1, 6).Value = "Name";
                _sheet.Cell(1, 7).Value = "Value";
                _sheet.Cell(1, 8).Value = "Format";
                _sheet.Row(1).Style.Font.Bold = true;
                _nextRow = 2;
            }

            Path = path;
            IsLogging = true;
            RowsWritten = 0;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Append(IEnumerable<DataLogSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        lock (_sync)
        {
            if (_sheet is null || _workbook is null || Path is null)
            {
                return;
            }

            foreach (var sample in samples)
            {
                _sheet.Cell(_nextRow, 1).Value = sample.Timestamp.ToString("o", CultureInfo.InvariantCulture);
                _sheet.Cell(_nextRow, 2).Value = sample.Document;
                _sheet.Cell(_nextRow, 3).Value = sample.Connection;
                _sheet.Cell(_nextRow, 4).Value = sample.SlaveId;
                _sheet.Cell(_nextRow, 5).Value = sample.Address;
                _sheet.Cell(_nextRow, 6).Value = sample.Name;
                if (sample.NumericValue is { } numeric)
                {
                    _sheet.Cell(_nextRow, 7).Value = numeric;
                }
                else if (!string.IsNullOrWhiteSpace(sample.FormattedValue) &&
                         double.TryParse(sample.FormattedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                {
                    _sheet.Cell(_nextRow, 7).Value = parsed;
                }
                else
                {
                    _sheet.Cell(_nextRow, 7).Value = sample.DisplayValue;
                }

                _sheet.Cell(_nextRow, 8).Value = sample.Format;
                _nextRow++;
                RowsWritten++;
            }

            _workbook.SaveAs(Path);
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
        if (_workbook is not null && Path is not null)
        {
            try
            {
                _workbook.SaveAs(Path);
            }
            catch
            {
                // best effort
            }
        }

        try
        {
            _workbook?.Dispose();
        }
        catch
        {
            // best effort
        }

        _workbook = null;
        _sheet = null;
        IsLogging = false;
        Path = null;
    }
}
