using Avalonia.Controls;
using Avalonia.Interactivity;
using ModbusMonitor.App.Simulator.ViewModels;
using ModbusMonitor.App.Views;

namespace ModbusMonitor.App.Simulator.Views;

public partial class SimulatorDocumentWindow : Window
{
    private bool _suppressCloseHandling;

    public SimulatorDocumentWindow()
    {
        InitializeComponent();
        Closing += OnClosing;
        Activated += (_, _) => ActivatedDocument?.Invoke(this, Document);
        Opened += (_, _) => WindowScreenFit.Fit(this, preferredWidth: 1240, preferredHeight: 980);
    }

    public SimulatorViewModel? Document => DataContext as SimulatorViewModel;

    public event EventHandler<SimulatorViewModel?>? ActivatedDocument;

    public event EventHandler<SimulatorViewModel>? RedockRequested;

    public event EventHandler<SimulatorViewModel>? CloseDocumentRequested;

    public void CloseWithoutCallback()
    {
        _suppressCloseHandling = true;
        Close();
    }

    private void OnRedock(object? sender, RoutedEventArgs e)
    {
        if (Document is null)
        {
            return;
        }

        RedockRequested?.Invoke(this, Document);
    }

    private void OnCloseDocument(object? sender, RoutedEventArgs e)
    {
        if (Document is null)
        {
            return;
        }

        CloseDocumentRequested?.Invoke(this, Document);
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_suppressCloseHandling || Document is null)
        {
            return;
        }

        e.Cancel = true;
        RedockRequested?.Invoke(this, Document);
    }
}
