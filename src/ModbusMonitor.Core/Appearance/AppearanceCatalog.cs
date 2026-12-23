namespace ModbusMonitor.Core.Appearance;

public static class AppearanceCatalog
{
    public static IReadOnlyList<string> UiFonts { get; } =
    [
        "Segoe UI",
        "Tahoma",
        "Calibri",
        "Verdana",
        "Arial",
        "Inter",
        "Georgia"
    ];

    public static IReadOnlyList<string> GridFonts { get; } =
    [
        "Consolas",
        "Cascadia Mono",
        "Courier New",
        "Lucida Console",
        "Segoe UI"
    ];

    public static double CornerRadius(UiStyle style) => style == UiStyle.Modern ? 6 : 0;

    public static double RowHeight(GridDensity density) => density switch
    {
        GridDensity.Compact => 18,
        GridDensity.Comfortable => 28,
        _ => 22
    };

    public static AppearancePalette GetPalette(ColorTheme theme) => theme switch
    {
        ColorTheme.Paper => Paper,
        ColorTheme.Forest => Forest,
        ColorTheme.HighContrast => HighContrast,
        ColorTheme.Midnight => Midnight,
        _ => Steel
    };

    public static AppearancePalette Steel { get; } = new()
    {
        Name = "Steel",
        Bg0 = "#E4EBF3",
        Bg1 = "#FBFCF8",
        Bg2 = "#D2DEEB",
        Border = "#6E8499",
        GridLine = "#B0C2D4",
        Accent = "#1A5F8A",
        AccentMuted = "#2A75A5",
        AccentSoft = "#D6E8F4",
        AccentBorder = "#134866",
        Text = "#1C2833",
        HeaderBg = "#AFC6DC",
        HeaderText = "#102433",
        Warn = "#F3E2A0",
        StatusBg = "#9EB6CC",
        StatusText = "#1C2833",
        MenuBg = "#DCE6F0",
        TabIdle = "#C2D2E3",
        TabHover = "#D5E3F0",
        TabSelected = "#F4F8FC",
        AltRow = "#EAF2F8",
        Splitter = "#7E97AE",
        Success = "#2E6B4F",
        TrafficBg = "#F7FAFC"
    };

    public static AppearancePalette Paper { get; } = new()
    {
        Name = "Paper",
        Bg0 = "#F4F1EA",
        Bg1 = "#FFFDF8",
        Bg2 = "#E7E1D6",
        Border = "#8A8175",
        GridLine = "#D5CFC4",
        Accent = "#8C3A2F",
        AccentMuted = "#A55246",
        AccentSoft = "#F3D9D4",
        AccentBorder = "#6E2C24",
        Text = "#2A241E",
        HeaderBg = "#E4D8C8",
        HeaderText = "#2A241E",
        Warn = "#F6E3A1",
        StatusBg = "#D9CDBA",
        StatusText = "#2A241E",
        MenuBg = "#EFEAE2",
        TabIdle = "#E4DDD2",
        TabHover = "#F3EEE6",
        TabSelected = "#FFFDF8",
        AltRow = "#F7F3EC",
        Splitter = "#A89886",
        Success = "#3D6B4F",
        TrafficBg = "#FFFDF8"
    };

    public static AppearancePalette Forest { get; } = new()
    {
        Name = "Forest",
        Bg0 = "#E6EFE8",
        Bg1 = "#F7FBF8",
        Bg2 = "#D3E2D6",
        Border = "#6D8A74",
        GridLine = "#B7CDBB",
        Accent = "#1F6B45",
        AccentMuted = "#2E8660",
        AccentSoft = "#D4EDDF",
        AccentBorder = "#154A30",
        Text = "#1A2B20",
        HeaderBg = "#B7D0BE",
        HeaderText = "#102418",
        Warn = "#F3E2A0",
        StatusBg = "#A9C4B0",
        StatusText = "#102418",
        MenuBg = "#DCE8DF",
        TabIdle = "#C9DCCE",
        TabHover = "#DCEBDF",
        TabSelected = "#F7FBF8",
        AltRow = "#EEF6F0",
        Splitter = "#7D9A84",
        Success = "#1F6B45",
        TrafficBg = "#F7FBF8"
    };

    public static AppearancePalette HighContrast { get; } = new()
    {
        Name = "High contrast",
        Bg0 = "#FFFFFF",
        Bg1 = "#FFFFFF",
        Bg2 = "#E6E6E6",
        Border = "#000000",
        GridLine = "#000000",
        Accent = "#000000",
        AccentMuted = "#333333",
        AccentSoft = "#C8C8C8",
        AccentBorder = "#000000",
        Text = "#000000",
        HeaderBg = "#000000",
        HeaderText = "#FFFFFF",
        Warn = "#FFFF00",
        StatusBg = "#000000",
        StatusText = "#FFFFFF",
        MenuBg = "#FFFFFF",
        TabIdle = "#E6E6E6",
        TabHover = "#CCCCCC",
        TabSelected = "#FFFFFF",
        AltRow = "#F2F2F2",
        Splitter = "#000000",
        Success = "#006400",
        TrafficBg = "#FFFFFF"
    };

    public static AppearancePalette Midnight { get; } = new()
    {
        Name = "Midnight",
        IsDark = true,
        Bg0 = "#1B2430",
        Bg1 = "#243140",
        Bg2 = "#2C3B4E",
        Border = "#5C738A",
        GridLine = "#3E5166",
        Accent = "#4EA0D8",
        AccentMuted = "#6BB4E4",
        AccentSoft = "#1E3A52",
        AccentBorder = "#2E6F99",
        Text = "#E7EEF5",
        HeaderBg = "#1A3148",
        HeaderText = "#E7EEF5",
        Warn = "#5C4E22",
        StatusBg = "#15202B",
        StatusText = "#E7EEF5",
        MenuBg = "#243140",
        TabIdle = "#2A3A4C",
        TabHover = "#33485E",
        TabSelected = "#1B2430",
        AltRow = "#2A3848",
        Splitter = "#4E6478",
        Success = "#7DCEA0",
        TrafficBg = "#1A2330"
    };
}
