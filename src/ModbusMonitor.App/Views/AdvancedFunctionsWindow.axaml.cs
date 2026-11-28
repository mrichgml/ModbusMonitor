using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class AdvancedFunctionsWindow : Window
{
    public AdvancedFunctionsWindow()
    {
        InitializeComponent();
    }

    public AdvancedFunctionsWindow(AdvancedFunctionsViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
    }
}
