namespace ModbusMonitor.Core.Appearance;

public static class ThemeLibrary
{
    public static IReadOnlyList<(string Label, ColorTheme Theme)> BuiltInThemes { get; } =
    [
        ("Steel", ColorTheme.Steel),
        ("Paper", ColorTheme.Paper),
        ("Forest", ColorTheme.Forest),
        ("High contrast", ColorTheme.HighContrast),
        ("Midnight", ColorTheme.Midnight)
    ];

    public static bool IsBuiltInName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        return BuiltInThemes.Any(theme => string.Equals(theme.Label, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static string? NameError(string? name, IEnumerable<CustomTheme> themes, string? ignoreId)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return "Enter a theme name.";
        }

        if (IsBuiltInName(trimmed))
        {
            return "That name is used by a built-in theme. Choose another name.";
        }

        if (themes.Any(theme =>
                !string.Equals(theme.Id, ignoreId, StringComparison.Ordinal) &&
                string.Equals(theme.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return "A theme with that name already exists.";
        }

        return null;
    }

    public static string CopyName(string sourceName, IEnumerable<string> existingNames)
    {
        var taken = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        var stem = (string.IsNullOrWhiteSpace(sourceName) ? "Theme" : sourceName.Trim()) + " copy";
        if (IsAvailable(stem, taken))
        {
            return stem;
        }

        for (var index = 2; index < 1000; index++)
        {
            var candidate = stem + " " + index;
            if (IsAvailable(candidate, taken))
            {
                return candidate;
            }
        }

        return stem + " " + Guid.NewGuid().ToString("N")[..6];
    }

    public static AppearancePalette Resolve(AppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!string.IsNullOrWhiteSpace(settings.CustomThemeId))
        {
            var custom = settings.CustomThemes?.FirstOrDefault(theme => theme.Id == settings.CustomThemeId);
            if (custom is not null)
            {
                return custom.ToPalette();
            }
        }

        return AppearanceCatalog.GetPalette(settings.Theme);
    }

    private static bool IsAvailable(string name, HashSet<string> taken) =>
        !taken.Contains(name) && !IsBuiltInName(name);
}
