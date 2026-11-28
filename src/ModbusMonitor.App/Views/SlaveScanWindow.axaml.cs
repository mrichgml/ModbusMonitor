using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class SlaveScanWindow : Window
{
    public SlaveScanWindow()
    {
        InitializeComponent();
    }

    public SlaveScanWindow(SlaveScanViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
    }
}
