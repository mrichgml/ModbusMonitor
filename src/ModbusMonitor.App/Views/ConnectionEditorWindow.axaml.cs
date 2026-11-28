using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class ConnectionEditorWindow : Window
{
    public ConnectionEditorWindow()
    {
        InitializeComponent();
    }

    public ConnectionEditorWindow(ConnectionEditorViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(ConnectionEditorViewModel.DialogResult))
            {
                Close(viewModel.DialogResult);
            }

            await Task.CompletedTask;
        };
    }
}
