using Avalonia.Controls;
using ModbusMonitor.App.ViewModels;

namespace ModbusMonitor.App.Views;

public partial class PollDocumentView : UserControl
{
    private PollDocumentViewModel? _document;

    public PollDocumentView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => Detach();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        _document = DataContext as PollDocumentViewModel;
        if (_document is null)
        {
            return;
        }

        _document.AdvancedConnectionRequested += OnAdvancedConnection;
        _document.AdvancedDefinitionRequested += OnAdvancedDefinition;
    }

    private void Detach()
    {
        if (_document is null)
        {
            return;
        }

        _document.AdvancedConnectionRequested -= OnAdvancedConnection;
        _document.AdvancedDefinitionRequested -= OnAdvancedDefinition;
        _document = null;
    }

    private async void OnAdvancedConnection(object? sender, EventArgs e)
    {
        if (_document is null || GetOwner() is not { } owner)
        {
            return;
        }

        var editor = new ConnectionEditorViewModel(_document.Connection);
        var window = new ConnectionEditorWindow(editor);
        if (await window.ShowDialog<bool>(owner))
        {
            _document.ApplyConnection(editor.ToSettings());
        }
    }

    private async void OnAdvancedDefinition(object? sender, EventArgs e)
    {
        if (_document is null || GetOwner() is not { } owner)
        {
            return;
        }

        var editor = new PollDefinitionEditorViewModel(_document.Definition);
        var window = new PollDefinitionEditorWindow(editor);
        if (await window.ShowDialog<bool>(owner))
        {
            _document.ApplyDefinition(editor.ToDefinition());
        }
    }

    private Window? GetOwner() => TopLevel.GetTopLevel(this) as Window;
}
