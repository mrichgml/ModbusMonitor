using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Workspace;

public sealed class WorkspaceDocument
{
    public string Title { get; set; } = "Poll";

    public ConnectionSettings Connection { get; set; } = new();

    public PollDefinition Definition { get; set; } = new();

    public List<string> CellNames { get; set; } = [];

    public List<DisplayFormat> CellFormats { get; set; } = [];

    public List<double> CellScales { get; set; } = [];

    public List<double> CellOffsets { get; set; } = [];

    /// <summary>Per-cell highlight backgrounds (empty string = default).</summary>
    public List<string> CellBackgrounds { get; set; } = [];

    /// <summary>Per-cell watch values (empty string = no watch). A match pauses polling.</summary>
    public List<string> CellWatches { get; set; } = [];

    /// <summary>True when this document was an undocked floating window.</summary>
    public bool IsFloating { get; set; }
}

public sealed class WorkspaceFile
{
    public int Version { get; set; } = 1;

    public List<WorkspaceDocument> Documents { get; set; } = [];
}
