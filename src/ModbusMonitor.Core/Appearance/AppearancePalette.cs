namespace ModbusMonitor.Core.Appearance;

/// <summary>Hex colors applied to the named application brushes.</summary>
public sealed class AppearancePalette
{
    public required string Name { get; init; }

    public bool IsDark { get; init; }

    public required string Bg0 { get; init; }
    public required string Bg1 { get; init; }
    public required string Bg2 { get; init; }
    public required string Border { get; init; }
    public required string GridLine { get; init; }
    public required string Accent { get; init; }
    public required string AccentMuted { get; init; }
    public required string AccentSoft { get; init; }
    public required string AccentBorder { get; init; }
    public required string Text { get; init; }
    public required string HeaderBg { get; init; }
    public required string HeaderText { get; init; }
    public required string Warn { get; init; }
    public required string StatusBg { get; init; }
    public required string StatusText { get; init; }
    public required string MenuBg { get; init; }
    public required string TabIdle { get; init; }
    public required string TabHover { get; init; }
    public required string TabSelected { get; init; }
    public required string AltRow { get; init; }
    public required string Splitter { get; init; }
    public required string Success { get; init; }
    public required string TrafficBg { get; init; }
}
