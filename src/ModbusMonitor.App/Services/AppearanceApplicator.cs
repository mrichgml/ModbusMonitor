using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using ModbusMonitor.App.Views;
using ModbusMonitor.Core.Appearance;

namespace ModbusMonitor.App.Services;

/// <summary>
/// Pushes <see cref="AppearanceSettings"/> into the live application resources.
/// Brushes are updated in place so existing DynamicResource references repaint.
/// </summary>
public static class AppearanceApplicator
{
    public static void Apply(AppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        settings.Normalize();
        ApplyPalette(app, settings, ThemeLibrary.Resolve(settings));
    }

    public static void Apply(AppearanceSettings settings, AppearancePalette palette)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(palette);
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        settings.Normalize();
        ApplyPalette(app, settings, palette);
    }

    private static void ApplyPalette(Application app, AppearanceSettings settings, AppearancePalette palette)
    {
        app.RequestedThemeVariant = palette.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;

        SetColor(app, "AppBg0", palette.Bg0);
        SetColor(app, "AppBg1", palette.Bg1);
        SetColor(app, "AppBg2", palette.Bg2);
        SetColor(app, "AppBorder", palette.Border);
        SetColor(app, "AppGridLine", palette.GridLine);
        SetColor(app, "AppAccent", palette.Accent);
        SetColor(app, "AppAccentMuted", palette.AccentMuted);
        SetColor(app, "AppAccentSoft", palette.AccentSoft);
        SetColor(app, "AppAccentBorder", palette.AccentBorder);
        SetColor(app, "AppText", palette.Text);
        SetColor(app, "AppHeaderBg", palette.HeaderBg);
        SetColor(app, "AppHeaderText", palette.HeaderText);
        SetColor(app, "AppWarn", palette.Warn);
        SetColor(app, "AppStatusBg", palette.StatusBg);
        SetColor(app, "AppStatusText", palette.StatusText);
        SetColor(app, "AppMenuBg", palette.MenuBg);
        SetColor(app, "AppTabIdle", palette.TabIdle);
        SetColor(app, "AppTabHover", palette.TabHover);
        SetColor(app, "AppTabSelected", palette.TabSelected);
        SetColor(app, "AppAltRow", palette.AltRow);
        SetColor(app, "AppSplitter", palette.Splitter);
        SetColor(app, "AppSuccess", palette.Success);
        SetColor(app, "AppTrafficBg", palette.TrafficBg);

        app.Resources["AppUiFont"] = new FontFamily(settings.UiFont + ", Segoe UI, sans-serif");
        app.Resources["AppGridFont"] = new FontFamily(settings.GridFont + ", Consolas, Courier New, monospace");
        app.Resources["AppUiFontSize"] = settings.UiFontSize;
        app.Resources["AppGridFontSize"] = settings.GridFontSize;
        app.Resources["AppRowHeight"] = AppearanceCatalog.RowHeight(settings.Density);
        app.Resources["AppCorner"] = new CornerRadius(AppearanceCatalog.CornerRadius(settings.Style));

        Win32SquareCorners.SquareWindows = settings.Style == UiStyle.Classic;
        Win32SquareCorners.RefreshOpenWindows();
    }

    private static void SetColor(Application app, string key, string hex)
    {
        var color = Color.Parse(hex);
        if (app.Resources.TryGetValue(key, out var existing) && existing is SolidColorBrush brush)
        {
            brush.Color = color;
            return;
        }

        app.Resources[key] = new SolidColorBrush(color);
    }
}
