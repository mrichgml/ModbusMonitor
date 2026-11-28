using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class PollDefinitionEditorWindow : Window
{
    public PollDefinitionEditorWindow()
    {
        InitializeComponent();
    }

    public PollDefinitionEditorWindow(PollDefinitionEditorViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, accepted) => Close(accepted);
    }
}
