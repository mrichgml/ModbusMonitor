using System.Reflection;
using System.Text;
using Avalonia.Platform;
using ModbusMonitor.Core.Help;

namespace ModbusMonitor.App.Help;

/// <summary>
/// Loads the embedded user manual and images from Avalonia resources.
/// </summary>
public static class HelpManualLoader
{
    public const string AssetPathRoot = "avares://ModbusMonitor.App/Assets/Help";
    public const string ManualResourceUri = AssetPathRoot + "/user-manual.md";

    public static string LoadRawMarkdown()
    {
        var uri = new Uri(ManualResourceUri);
        using var stream = AssetLoader.Open(uri);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public static (string PreparedMarkdown, IReadOnlyList<HelpManualDocument.Topic> Topics) Load()
    {
        var raw = LoadRawMarkdown();
        var prepared = HelpManualDocument.PrepareForDisplay(raw, AssetPathRoot);
        var topics = HelpManualDocument.ParseTopics(prepared);
        return (prepared, topics);
    }

    public static string? TryGetInformationalVersion() =>
        Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
}
