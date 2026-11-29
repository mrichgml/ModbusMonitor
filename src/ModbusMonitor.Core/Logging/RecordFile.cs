namespace ModbusMonitor.Core.Logging;

public enum RecordFileKind
{
    Unknown = 0,
    Traffic = 1,
    DataCsv = 2,
    DataExcel = 3
}

/// <summary>Parsed traffic recording or data log for the built-in viewer.</summary>
public sealed class RecordFile
{
    public required string Path { get; init; }

    public RecordFileKind Kind { get; init; }

    public IReadOnlyList<TrafficEntry> Traffic { get; init; } = [];

    public IReadOnlyList<DataLogSample> Samples { get; init; } = [];

    public IReadOnlyList<string> Notes { get; init; } = [];

    public bool Truncated { get; init; }

    public int TotalRead { get; init; }

    public string? Error { get; init; }

    public bool IsTraffic => Kind is RecordFileKind.Traffic;

    public bool IsData => Kind is RecordFileKind.DataCsv or RecordFileKind.DataExcel;
}
