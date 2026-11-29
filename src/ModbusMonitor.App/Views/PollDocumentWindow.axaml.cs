using Avalonia.Controls;
using Avalonia.Interactivity;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class PollDocumentWindow : Window
{
    private bool _suppressCloseHandling;

    public PollDocumentWindow()
    {
        InitializeComponent();
        Closing += OnClosing;
        Activated += (_, _) => ActivatedDocument?.Invoke(this, Document);
        Opened += (_, _) => FitPanesToScreen();
    }

    private void FitPanesToScreen()
    {
        const double floatingToolbar = 52;
        const double extraTable = 240;
        var content = DocumentView?.GetProtectedContentHeight() ?? 520;
        WindowScreenFit.Fit(this, preferredWidth: 1180, preferredHeight: content + floatingToolbar + extraTable);
    }

    public PollDocumentViewModel? Document => DataContext as PollDocumentViewModel;

    public event EventHandler<PollDocumentViewModel?>? ActivatedDocument;

    public event EventHandler<PollDocumentViewModel>? RedockRequested;

    public event EventHandler<PollDocumentViewModel>? CloseDocumentRequested;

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

        // Title-bar X redocks so work is not lost accidentally.
        e.Cancel = true;
        RedockRequested?.Invoke(this, Document);
    }
}
