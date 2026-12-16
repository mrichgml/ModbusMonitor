using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ModbusMonitor.App.Views;

public partial class WatchValueWindow : Window
{
    public WatchValueWindow()
    {
        InitializeComponent();
    }

    public WatchValueWindow(ushort address, string initial) : this()
    {
        PromptText.Text = $"Watch address {address} for this value. Type it the way it appears in the Value column.";
        ValueBox.Text = initial;
    }

    public string Result { get; private set; } = string.Empty;

    private void OnSet(object? sender, RoutedEventArgs e)
    {
        Result = ValueBox.Text ?? string.Empty;
        Close(true);
    }

    private void OnClear(object? sender, RoutedEventArgs e)
    {
        Result = string.Empty;
        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
