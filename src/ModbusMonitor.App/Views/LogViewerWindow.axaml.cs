using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class LogViewerWindow : Window
{
    public LogViewerWindow()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            Win32SquareCorners.Apply(this);
            WindowScreenFit.Fit(this, 1280, 720);
        };
    }

    public LogViewerWindow(LogViewerViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private LogViewerViewModel? Vm => DataContext as LogViewerViewModel;

    private async void OnOpenFile(object? sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open recording",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Recordings")
                {
                    Patterns = ["*.log", "*.txt", "*.csv", "*.xlsx"]
                },
                new FilePickerFileType("Traffic log") { Patterns = ["*.log", "*.txt"] },
                new FilePickerFileType("Data log") { Patterns = ["*.csv", "*.xlsx"] }
            ]
        });

        if (files.Count == 0)
        {
            return;
        }

        Vm.LoadPath(files[0].Path.LocalPath);
    }
}
