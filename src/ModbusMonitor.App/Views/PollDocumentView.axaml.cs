using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Data;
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
        _document.PropertyChanged += OnDocumentPropertyChanged;
        RebuildGridColumns();
    }

    private void Detach()
    {
        if (_document is null)
        {
            return;
        }

        _document.AdvancedConnectionRequested -= OnAdvancedConnection;
        _document.AdvancedDefinitionRequested -= OnAdvancedDefinition;
        _document.PropertyChanged -= OnDocumentPropertyChanged;
        _document = null;
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PollDocumentViewModel.DisplayColumns)
            or nameof(PollDocumentViewModel.RegisterRows))
        {
            RebuildGridColumns();
        }
    }

    private void RebuildGridColumns()
    {
        if (_document is null)
        {
            return;
        }

        var columns = Math.Clamp((int)_document.DisplayColumns, 1, 8);
        RegisterGrid.Columns.Clear();

        for (var group = 0; group < columns; group++)
        {
            var index = group;
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Addr",
                Binding = new Binding($"Slots[{index}].Cell.AddressDisplay"),
                Width = new DataGridLength(54),
                IsReadOnly = true
            });
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding($"Slots[{index}].Cell.Name") { Mode = BindingMode.TwoWay },
                Width = new DataGridLength(88)
            });
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Value",
                Binding = new Binding($"Slots[{index}].Cell.DisplayValue"),
                Width = new DataGridLength(88),
                IsReadOnly = true
            });
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Fmt",
                Binding = new Binding($"Slots[{index}].Cell.FormatAbbrev"),
                Width = new DataGridLength(64),
                IsReadOnly = true
            });
        }
    }

    private void OnRegisterCurrentCellChanged(object? sender, EventArgs e)
    {
        if (_document is null || RegisterGrid.CurrentColumn is null || RegisterGrid.SelectedItem is not RegisterRowViewModel row)
        {
            return;
        }

        var columnIndex = RegisterGrid.Columns.IndexOf(RegisterGrid.CurrentColumn);
        if (columnIndex < 0)
        {
            return;
        }

        var group = columnIndex / 4;
        if (group < 0 || group >= row.Slots.Count)
        {
            return;
        }

        if (row.Slots[group].Cell is { } cell)
        {
            _document.SelectCellCommand.Execute(cell);
        }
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
