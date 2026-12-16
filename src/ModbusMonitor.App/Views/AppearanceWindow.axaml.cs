using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class AppearanceWindow : Window
{
    private bool _finished;

    public AppearanceWindow()
    {
        InitializeComponent();
    }

    public AppearanceWindow(AppearanceViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.CloseRequested += (_, accepted) =>
        {
            _finished = true;
            Close(accepted);
        };
        viewModel.EditThemeRequested += (_, _) => _ = EditThemeAsync();
    }

    private async Task EditThemeAsync()
    {
        if (DataContext is not AppearanceViewModel viewModel)
        {
            return;
        }

        var draft = viewModel.CreateDraft();
        var editor = new ThemeEditorViewModel(draft, viewModel.SelectedTheme?.IsCustom == true, viewModel.CustomThemes);
        editor.PreviewRequested += (_, theme) => viewModel.PreviewTheme(theme);
        var window = new ThemeEditorWindow(editor);
        if (await window.ShowDialog<bool>(this))
        {
            viewModel.CommitTheme(editor.ToTheme());
            return;
        }

        viewModel.ApplyCurrent();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!_finished && DataContext is AppearanceViewModel viewModel)
        {
            _finished = true;
            viewModel.Revert();
        }

        base.OnClosing(e);
    }
}
