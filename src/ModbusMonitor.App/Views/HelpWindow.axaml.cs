using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ModbusMonitor.App.Views;

public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
