using Avalonia;
using Avalonia.Controls;

namespace ModbusMonitor.App.Views;

/// <summary>
/// Sizes a window toward a preferred size, then clamps to the screen working area.
/// </summary>
internal static class WindowScreenFit
{
    public static void Fit(Window window, double preferredWidth, double preferredHeight, double margin = 24)
    {
        ArgumentNullException.ThrowIfNull(window);

        var scaling = window.RenderScaling <= 0 ? 1 : window.RenderScaling;
        var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
        if (screen is null)
        {
            window.Width = preferredWidth;
            window.Height = preferredHeight;
            return;
        }

        var work = screen.WorkingArea;
        var maxWidth = Math.Max(window.MinWidth, work.Width / scaling - margin);
        var maxHeight = Math.Max(window.MinHeight, work.Height / scaling - margin);
        window.Width = Math.Clamp(preferredWidth, window.MinWidth, maxWidth);
        window.Height = Math.Clamp(preferredHeight, window.MinHeight, maxHeight);

        var pixelWidth = (int)Math.Round(window.Width * scaling);
        var pixelHeight = (int)Math.Round(window.Height * scaling);
        var x = window.Position.X;
        var y = window.Position.Y;
        if (x + pixelWidth > work.X + work.Width)
        {
            x = work.X + work.Width - pixelWidth;
        }

        if (y + pixelHeight > work.Y + work.Height)
        {
            y = work.Y + work.Height - pixelHeight;
        }

        if (x < work.X)
        {
            x = work.X;
        }

        if (y < work.Y)
        {
            y = work.Y;
        }

        window.Position = new PixelPoint(x, y);
    }
}
