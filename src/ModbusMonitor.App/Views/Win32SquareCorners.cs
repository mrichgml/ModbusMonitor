using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;

namespace ModbusMonitor.App.Views;

/// <summary>
/// Sets Windows 11 DWM corner preference on Avalonia windows and popup HWNDs.
/// Classic style forces square corners. Modern style asks Windows to round them.
/// Pair with <see cref="Win32PlatformOptions.OverlayPopups"/> so menus and ComboBoxes
/// stay inside the parent window when possible; their radius then follows AppCorner.
/// </summary>
internal static class Win32SquareCorners
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpDoNotRound = 1;
    private const int DwmwcpRound = 2;

    private static bool _installed;

    /// <summary>Classic style forces square corners. Modern style rounds them.</summary>
    public static bool SquareWindows { get; set; } = true;

    public static void Install()
    {
        if (_installed || !OperatingSystem.IsWindows())
        {
            return;
        }

        _installed = true;

        Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => Apply(window));

        // Fallback when a platform still creates a real popup HWND (OverlayPopups=false path).
        PopupRoot.TemplateAppliedEvent.AddClassHandler<PopupRoot>((popup, _) => ApplyTopLevel(popup));
    }

    public static void Apply(Window window)
    {
        if (!OperatingSystem.IsWindows() || window is null)
        {
            return;
        }

        var corner = SquareWindows
            ? Win32Properties.WindowCornerPreference.DoNotRound
            : Win32Properties.WindowCornerPreference.Round;
        Win32Properties.SetWindowCornerPreference(window, corner);
        ApplyTopLevel(window);
    }

    public static void ApplyTopLevel(TopLevel topLevel)
    {
        if (!OperatingSystem.IsWindows() || topLevel is null)
        {
            return;
        }

        void ApplyHandle()
        {
            var handle = topLevel.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            var preference = SquareWindows ? DwmwcpDoNotRound : DwmwcpRound;
            _ = DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        }

        if (topLevel.TryGetPlatformHandle() is not null)
        {
            ApplyHandle();
            return;
        }

        EventHandler? opened = null;
        opened = (_, _) =>
        {
            topLevel.Opened -= opened;
            ApplyHandle();
        };
        topLevel.Opened += opened;
    }

    public static void RefreshOpenWindows()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        foreach (var window in desktop.Windows)
        {
            Apply(window);
        }
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);
}
