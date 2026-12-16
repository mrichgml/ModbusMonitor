namespace ModbusMonitor.Core.Appearance;

public enum UiStyle
{
    Classic = 0,
    Modern = 1
}

public enum ColorTheme
{
    Steel = 0,
    Paper = 1,
    Forest = 2,
    HighContrast = 3,
    Midnight = 4
}

public enum GridDensity
{
    Compact = 0,
    Normal = 1,
    Comfortable = 2
}

/// <summary>User-level visual preferences, stored outside the workspace file.</summary>
public sealed class AppearanceSettings
{
    public UiStyle Style { get; set; } = UiStyle.Classic;

    public ColorTheme Theme { get; set; } = ColorTheme.Steel;

    public string UiFont { get; set; } = "Segoe UI";

    public double UiFontSize { get; set; } = 12;

    public string GridFont { get; set; } = "Consolas";

    public double GridFontSize { get; set; } = 12;

    public GridDensity Density { get; set; } = GridDensity.Normal;

    /// <summary>Selected custom theme. Null uses <see cref="Theme"/>.</summary>
    public string? CustomThemeId { get; set; }

    public List<CustomTheme> CustomThemes { get; set; } = [];

    public AppearanceSettings Clone() => new()
    {
        Style = Style,
        Theme = Theme,
        UiFont = UiFont,
        UiFontSize = UiFontSize,
        GridFont = GridFont,
        GridFontSize = GridFontSize,
        Density = Density,
        CustomThemeId = CustomThemeId,
        CustomThemes = CustomThemes?.Select(theme => theme.Clone()).ToList() ?? []
    };

    public void Normalize()
    {
        UiFontSize = Math.Clamp(UiFontSize, 10, 22);
        GridFontSize = Math.Clamp(GridFontSize, 10, 22);
        if (string.IsNullOrWhiteSpace(UiFont))
        {
            UiFont = "Segoe UI";
        }

        if (string.IsNullOrWhiteSpace(GridFont))
        {
            GridFont = "Consolas";
        }

        CustomThemes ??= [];
        foreach (var theme in CustomThemes)
        {
            theme.Normalize();
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        CustomThemes = CustomThemes.Where(theme => seen.Add(theme.Id)).ToList();

        if (string.IsNullOrWhiteSpace(CustomThemeId) || CustomThemes.All(theme => theme.Id != CustomThemeId))
        {
            CustomThemeId = null;
        }
    }
}
