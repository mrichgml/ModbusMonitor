namespace ModbusMonitor.Core.Display;

/// <summary>Preset backgrounds for highlighting one register or a visual grid line.</summary>
public static class RegisterLineColors
{
    public static IReadOnlyList<(string Name, string Hex)> Presets { get; } =
    [
        ("Yellow", "#FFF3B0"),
        ("Green", "#C8E6C9"),
        ("Cyan", "#B3E5FC"),
        ("Pink", "#F8BBD0"),
        ("Orange", "#FFE0B2"),
        ("Lavender", "#D1C4E9")
    ];

    public static bool IsSet(string? hex) => !string.IsNullOrWhiteSpace(hex);
}
