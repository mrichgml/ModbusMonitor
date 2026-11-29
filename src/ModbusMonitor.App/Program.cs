using Avalonia;
using Avalonia.Input;
using System;

namespace ModbusMonitor.App;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Embed menu/ComboBox popups in the parent window so Win11 DWM cannot round them.
            // Win32SquareCorners also forces DoNotRound on any remaining popup HWNDs.
            .With(new Win32PlatformOptions { OverlayPopups = true })
#if DEBUG
            // Keep F12 for the real-time chart; DevTools uses Ctrl+Shift+F12.
            .WithDeveloperTools(options => options.Gesture = KeyGesture.Parse("Ctrl+Shift+F12"))
#endif
            .WithInterFont()
            .LogToTrace();
}
