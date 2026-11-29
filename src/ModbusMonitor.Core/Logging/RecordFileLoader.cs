using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace ModbusMonitor.Core.Logging;

/// <summary>
/// Loads traffic recordings (tab-separated) and data logs (CSV or Excel).
/// </summary>
public static class RecordFileLoader
{
    public const int DefaultMaxRows = 50_000;

    public static RecordFileKind DetectKind(string path)
    {
        var ext = System.IO.Path.GetExtension(path);
        if (ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return RecordFileKind.DataExcel;
        }

        if (ext.Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return RecordFileKind.DataCsv;
        }

        if (ext.Equals(".log", StringComparison.OrdinalIgnoreCase) ||
            ext.Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            return RecordFileKind.Traffic;
        }

        return RecordFileKind.Unknown;
    }

    public static RecordFile Load(string path, int maxRows = DefaultMaxRows)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        maxRows = Math.Max(1, maxRows);

        if (!File.Exists(path))
        {
            return new RecordFile
            {
                Path = path,
                Kind = DetectKind(path),
                Error = "File not found."
            };
        }

        try
        {
            var hinted = DetectKind(path);
            return hinted == RecordFileKind.DataExcel
                ? LoadExcel(path, maxRows)
                : LoadText(path, hinted, maxRows);
        }
        catch (Exception ex)
        {
            return new RecordFile
            {
                Path = path,
                Kind = DetectKind(path),
                Error = ex.Message
            };
        }
    }

    public static IReadOnlyList<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        fields.Add(sb.ToString());
        return fields;
    }

    private static RecordFile LoadText(string path, RecordFileKind hinted, int maxRows)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var notes = new List<string>();
        var traffic = new List<TrafficEntry>();
        var samples = new List<DataLogSample>();
        var kind = hinted;
        var decided = hinted is RecordFileKind.Traffic or RecordFileKind.DataCsv;
        var skippedHeader = false;
        var truncated = false;

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (line[0] == '#')
            {
                notes.Add(line);
                continue;
            }

            if (!decided)
            {
                kind = line.Contains('\t') ? RecordFileKind.Traffic : RecordFileKind.DataCsv;
                decided = true;
            }

            if (kind == RecordFileKind.DataCsv && !skippedHeader && IsDataHeader(line))
            {
                skippedHeader = true;
                continue;
            }

            if (kind == RecordFileKind.Traffic && line.Contains('\t') == false && IsDataHeader(line))
            {
                kind = RecordFileKind.DataCsv;
                skippedHeader = true;
                continue;
            }

            if (traffic.Count + samples.Count >= maxRows)
            {
                truncated = true;
                break;
            }

            if (kind == RecordFileKind.Traffic)
            {
                traffic.Add(ParseTrafficLine(line));
            }
            else
            {
                samples.Add(ParseCsvSample(line));
            }
        }

        if (!decided)
        {
            kind = hinted == RecordFileKind.Unknown ? RecordFileKind.Traffic : hinted;
        }

        return new RecordFile
        {
            Path = path,
            Kind = kind,
            Traffic = traffic,
            Samples = samples,
            Notes = notes,
            Truncated = truncated,
            TotalRead = traffic.Count + samples.Count
        };
    }

    private static RecordFile LoadExcel(string path, int maxRows)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var last = sheet.LastRowUsed()?.RowNumber() ?? 1;
        var samples = new List<DataLogSample>();
        var truncated = false;
        var start = 1;
        if (IsDataHeader(string.Join(',', Enumerable.Range(1, 8).Select(c => CellText(sheet.Cell(1, c))))))
        {
            start = 2;
        }

        for (var row = start; row <= last; row++)
        {
            if (samples.Count >= maxRows)
            {
                truncated = true;
                break;
            }

            var timestampText = CellText(sheet.Cell(row, 1));
            if (string.IsNullOrWhiteSpace(timestampText) &&
                string.IsNullOrWhiteSpace(CellText(sheet.Cell(row, 7))))
            {
                continue;
            }

            samples.Add(new DataLogSample
            {
                Timestamp = ParseTimestamp(timestampText),
                Document = CellText(sheet.Cell(row, 2)),
                Connection = CellText(sheet.Cell(row, 3)),
                SlaveId = ParseByte(CellText(sheet.Cell(row, 4))),
                Address = ParseUshort(CellText(sheet.Cell(row, 5))),
                Name = CellText(sheet.Cell(row, 6)),
                DisplayValue = CellText(sheet.Cell(row, 7)),
                Format = CellText(sheet.Cell(row, 8))
            });
        }

        return new RecordFile
        {
            Path = path,
            Kind = RecordFileKind.DataExcel,
            Samples = samples,
            Truncated = truncated,
            TotalRead = samples.Count
        };
    }

    private static bool IsDataHeader(string line) =>
        line.StartsWith("Timestamp", StringComparison.OrdinalIgnoreCase);

    private static TrafficEntry ParseTrafficLine(string line)
    {
        var parts = line.Split('\t');
        var timestamp = parts.Length > 0 ? ParseTimestamp(parts[0]) : DateTimeOffset.Now;
        var direction = parts.Length > 1 ? parts[1] : string.Empty;
        var connection = parts.Length > 2 ? parts[2] : string.Empty;
        var message = parts.Length > 3 ? string.Join('\t', parts.Skip(3)) : (parts.Length == 1 ? parts[0] : string.Empty);
        return new TrafficEntry
        {
            Timestamp = timestamp,
            Direction = direction,
            Connection = connection,
            Message = message,
            IsError = direction.Equals("ERR", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static DataLogSample ParseCsvSample(string line)
    {
        var fields = ParseCsvLine(line);
        string Field(int i) => i < fields.Count ? fields[i] : string.Empty;
        return new DataLogSample
        {
            Timestamp = ParseTimestamp(Field(0)),
            Document = Field(1),
            Connection = Field(2),
            SlaveId = ParseByte(Field(3)),
            Address = ParseUshort(Field(4)),
            Name = Field(5),
            DisplayValue = Field(6),
            Format = Field(7)
        };
    }

    private static DateTimeOffset ParseTimestamp(string text)
    {
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
        {
            return dto;
        }

        if (DateTime.TryParseExact(
                text,
                ["yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss", "o"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var dt))
        {
            return new DateTimeOffset(dt);
        }

        return DateTimeOffset.Now;
    }

    private static byte ParseByte(string text) =>
        byte.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : (byte)0;

    private static ushort ParseUshort(string text) =>
        ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : (ushort)0;

    private static string CellText(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return string.Empty;
        }

        return cell.DataType switch
        {
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            XLDataType.DateTime => cell.GetDateTime().ToString("o", CultureInfo.InvariantCulture),
            XLDataType.Boolean => cell.GetBoolean() ? "true" : "false",
            _ => cell.GetFormattedString()
        };
    }
}
