using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class DisplayStylesWindow : Window
{
    public DisplayStylesWindow()
    {
        InitializeComponent();
    }

    public DisplayStylesWindow(DisplayStylesViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, accepted) => Close(accepted);
    }
}
