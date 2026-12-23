namespace ModbusMonitor.Core.Appearance;

/// <summary>A user-saved palette. Built-in themes are not stored this way.</summary>
public sealed class CustomTheme
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "Custom";

    public bool IsDark { get; set; }

    public Dictionary<string, string> Colors { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static CustomTheme FromPalette(AppearancePalette palette, string name)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return new CustomTheme
        {
            Name = name,
            IsDark = palette.IsDark,
            Colors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["bg0"] = palette.Bg0,
                ["bg1"] = palette.Bg1,
                ["bg2"] = palette.Bg2,
                ["border"] = palette.Border,
                ["gridLine"] = palette.GridLine,
                ["accent"] = palette.Accent,
                ["accentMuted"] = palette.AccentMuted,
                ["accentSoft"] = palette.AccentSoft,
                ["accentBorder"] = palette.AccentBorder,
                ["text"] = palette.Text,
                ["headerBg"] = palette.HeaderBg,
                ["headerText"] = palette.HeaderText,
                ["warn"] = palette.Warn,
                ["statusBg"] = palette.StatusBg,
                ["statusText"] = palette.StatusText,
                ["menuBg"] = palette.MenuBg,
                ["tabIdle"] = palette.TabIdle,
                ["tabHover"] = palette.TabHover,
                ["tabSelected"] = palette.TabSelected,
                ["altRow"] = palette.AltRow,
                ["splitter"] = palette.Splitter,
                ["success"] = palette.Success,
                ["trafficBg"] = palette.TrafficBg
            }
        };
    }

    public string GetColor(string key)
    {
        Normalize();
        return Colors[key];
    }

    public AppearancePalette ToPalette()
    {
        Normalize();
        return new AppearancePalette
        {
            Name = Name,
            IsDark = IsDark,
            Bg0 = Colors["bg0"],
            Bg1 = Colors["bg1"],
            Bg2 = Colors["bg2"],
            Border = Colors["border"],
            GridLine = Colors["gridLine"],
            Accent = Colors["accent"],
            AccentMuted = Colors["accentMuted"],
            AccentSoft = Colors["accentSoft"],
            AccentBorder = Colors["accentBorder"],
            Text = Colors["text"],
            HeaderBg = Colors["headerBg"],
            HeaderText = Colors["headerText"],
            Warn = Colors["warn"],
            StatusBg = Colors["statusBg"],
            StatusText = Colors["statusText"],
            MenuBg = Colors["menuBg"],
            TabIdle = Colors["tabIdle"],
            TabHover = Colors["tabHover"],
            TabSelected = Colors["tabSelected"],
            AltRow = Colors["altRow"],
            Splitter = Colors["splitter"],
            Success = Colors["success"],
            TrafficBg = Colors["trafficBg"]
        };
    }

    public CustomTheme Clone() => new()
    {
        Id = Id,
        Name = Name,
        IsDark = IsDark,
        Colors = new Dictionary<string, string>(Colors ?? [], StringComparer.OrdinalIgnoreCase)
    };

    public void Normalize()
    {
        Name = string.IsNullOrWhiteSpace(Name) ? "Custom" : Name.Trim();
        if (string.IsNullOrWhiteSpace(Id))
        {
            Id = Guid.NewGuid().ToString("N");
        }

        var source = Colors ?? new Dictionary<string, string>();
        var fallback = FromPalette(AppearanceCatalog.Steel, "Steel");
        var normalized = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var slot in ThemeColorSlots.All)
        {
            source.TryGetValue(slot.Key, out var raw);
            normalized[slot.Key] = ThemeColors.TryNormalize(raw, out var hex)
                ? hex
                : fallback.Colors[slot.Key];
        }

        Colors = normalized;
    }
}
