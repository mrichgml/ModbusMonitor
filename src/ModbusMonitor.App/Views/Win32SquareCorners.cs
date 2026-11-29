using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace ModbusMonitor.App.Views;

/// <summary>
/// Disables Windows 11 DWM rounded corners on Avalonia windows and popup HWNDs.
/// Pair with <see cref="Win32PlatformOptions.OverlayPopups"/> so menus/ComboBoxes
/// stay inside the parent window when possible.
/// </summary>
internal static class Win32SquareCorners
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpDoNotRound = 1;

    private static bool _installed;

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

        Win32Properties.SetWindowCornerPreference(window, Win32Properties.WindowCornerPreference.DoNotRound);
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

            var preference = DwmwcpDoNotRound;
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

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);
}
