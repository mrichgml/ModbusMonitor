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
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PollDefinitionEditorViewModel.DialogResult))
            {
                Close(viewModel.DialogResult);
            }
        };
    }
}
