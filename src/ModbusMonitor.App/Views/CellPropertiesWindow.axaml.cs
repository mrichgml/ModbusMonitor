using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class CellPropertiesWindow : Window
{
    public CellPropertiesWindow()
    {
        InitializeComponent();
    }

    public CellPropertiesWindow(CellPropertiesViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, accepted) => Close(accepted);
    }
}
