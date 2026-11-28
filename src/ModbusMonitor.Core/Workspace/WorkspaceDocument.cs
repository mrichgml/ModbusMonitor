using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Workspace;

public sealed class WorkspaceDocument
{
    public string Title { get; set; } = "Poll";

    public ConnectionSettings Connection { get; set; } = new();

    public PollDefinition Definition { get; set; } = new();

    public List<string> CellNames { get; set; } = [];
}

public sealed class WorkspaceFile
{
    public int Version { get; set; } = 1;

    public List<WorkspaceDocument> Documents { get; set; } = [];
}
