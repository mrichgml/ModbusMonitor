using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ModbusMonitor.App.Services;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.App.Views;

namespace ModbusMonitor.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Win32SquareCorners.Install();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new AppServices();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(services),
            };
            Win32SquareCorners.Apply(desktop.MainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
