namespace ModbusMonitor.Core.Appearance;

public sealed record ThemeColorSlot(string Key, string Label, string Group);

public static class ThemeColorSlots
{
    public static IReadOnlyList<ThemeColorSlot> All { get; } =
    [
        new("bg0", "Window", "Surfaces"),
        new("bg1", "Cards and grid", "Surfaces"),
        new("bg2", "Toolbars", "Surfaces"),
        new("menuBg", "Menu", "Surfaces"),
        new("statusBg", "Status bar", "Surfaces"),
        new("statusText", "Status bar text", "Surfaces"),
        new("trafficBg", "Traffic log", "Surfaces"),
        new("tabIdle", "Tab", "Surfaces"),
        new("tabHover", "Tab hover", "Surfaces"),
        new("tabSelected", "Selected tab", "Surfaces"),

        new("text", "Text", "Text and accent"),
        new("accent", "Accent", "Text and accent"),
        new("accentMuted", "Accent hover", "Text and accent"),
        new("accentSoft", "Selection", "Text and accent"),
        new("accentBorder", "Accent border", "Text and accent"),
        new("success", "Success", "Text and accent"),

        new("headerBg", "Column header", "Grid"),
        new("headerText", "Column header text", "Grid"),
        new("gridLine", "Grid lines", "Grid"),
        new("altRow", "Alternate row", "Grid"),
        new("border", "Borders", "Grid"),
        new("splitter", "Splitter", "Grid"),
        new("warn", "Warning highlight", "Grid")
    ];
}
