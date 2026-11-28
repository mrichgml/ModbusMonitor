using System.Text.Json;
using System.Text.Json.Serialization;

namespace ModbusMonitor.Core.Workspace;

public sealed class WorkspaceService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task SaveAsync(string path, WorkspaceFile workspace, CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, workspace, Options, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WorkspaceFile> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        var workspace = await JsonSerializer.DeserializeAsync<WorkspaceFile>(stream, Options, cancellationToken)
            .ConfigureAwait(false);
        return workspace ?? new WorkspaceFile();
    }
}
