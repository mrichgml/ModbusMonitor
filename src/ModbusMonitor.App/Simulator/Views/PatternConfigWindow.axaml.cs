using Avalonia.Controls;
using ModbusMonitor.App.Simulator.ViewModels;

namespace ModbusMonitor.App.Simulator.Views;

public partial class PatternConfigWindow : Window
{
    public PatternConfigWindow()
    {
        InitializeComponent();
    }

    public PatternConfigWindow(PatternConfigViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, accepted) => Close(accepted);
    }
}
