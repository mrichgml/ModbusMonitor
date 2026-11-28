using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ModbusMonitor.App.Views;

public partial class WriteValueWindow : Window
{
    public WriteValueWindow()
    {
        InitializeComponent();
    }

    public WriteValueWindow(string prompt, string initial) : this()
    {
        PromptText.Text = prompt;
        ValueBox.Text = initial;
    }

    public string? Result { get; private set; }

    private void OnWrite(object? sender, RoutedEventArgs e)
    {
        Result = ValueBox.Text;
        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
