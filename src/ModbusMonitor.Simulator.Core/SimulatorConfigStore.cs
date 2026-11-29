using System.Text.Json;
using System.Text.Json.Serialization;

namespace ModbusMonitor.Simulator.Core;

public sealed class SimulatorConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public string FilePath { get; }

    public SimulatorConfigStore(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ModbusMonitor",
            "Simulator",
            "simulator-config.json");
    }

    public async Task<SimulatorConfig?> TryLoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(FilePath))
        {
            return null;
        }

        await using var stream = File.OpenRead(FilePath);
        var loaded = await JsonSerializer.DeserializeAsync<SimulatorConfig>(stream, JsonOptions, cancellationToken)
            .ConfigureAwait(false);
        loaded?.NormalizePatternLists();
        return loaded;
    }

    public SimulatorConfig? TryLoad()
    {
        if (!File.Exists(FilePath))
        {
            return null;
        }

        var json = File.ReadAllText(FilePath);
        var loaded = JsonSerializer.Deserialize<SimulatorConfig>(json, JsonOptions);
        loaded?.NormalizePatternLists();
        return loaded;
    }

    public async Task SaveAsync(SimulatorConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(FilePath);
        await JsonSerializer.SerializeAsync(stream, config, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    public void Save(SimulatorConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(FilePath, json);
    }
}