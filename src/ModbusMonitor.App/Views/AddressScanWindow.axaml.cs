using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class AddressScanWindow : Window
{
    public AddressScanWindow()
    {
        InitializeComponent();
    }

    public AddressScanWindow(AddressScanViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
        Closed += (_, _) => viewModel.StopScanCommand.Execute(null);
    }
}
