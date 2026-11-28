using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using ModbusMonitor.App.Converters;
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
            if (group > 0)
            {
                RegisterGrid.Columns.Add(CreateGroupSeparatorColumn());
            }

            var index = group;
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Addr",
                Binding = new Binding($"Slots[{index}].Cell.AddressDisplay"),
                Width = new DataGridLength(72),
                MinWidth = 56,
                IsReadOnly = true
            });
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding($"Slots[{index}].Cell.Name") { Mode = BindingMode.TwoWay },
                Width = new DataGridLength(88),
                MinWidth = 48
            });
            RegisterGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Value",
                Width = new DataGridLength(88),
                MinWidth = 56,
                IsReadOnly = true,
                CellTemplate = CreateValueCellTemplate(index)
            });
            RegisterGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Fmt",
                Binding = new Binding($"Slots[{index}].Cell.FormatAbbrev"),
                Width = new DataGridLength(56),
                MinWidth = 44,
                IsReadOnly = true
            });
        }
    }

    private static FuncDataTemplate<object> CreateValueCellTemplate(int slotIndex) =>
        new((_, _) =>
        {
            var text = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0)
            };
            text.Bind(TextBlock.TextProperty, new Binding($"Slots[{slotIndex}].Cell.DisplayValue"));
            text.Bind(TextBlock.ForegroundProperty,
                new Binding($"Slots[{slotIndex}].Cell.ForegroundHex") { Converter = HexToBrushConverter.Instance });
            return text;
        });

    /// <summary>
    /// Narrow solid bar between Addr/Name/Value/Fmt groups (layout: 4 data + optional sep).
    /// </summary>
    private static DataGridTemplateColumn CreateGroupSeparatorColumn()
    {
        var brush = new SolidColorBrush(Color.Parse("#6A6A6A"));
        return new DataGridTemplateColumn
        {
            Header = new Border
            {
                Background = brush,
                Margin = new Thickness(0),
                MinHeight = 16
            },
            Width = new DataGridLength(8),
            MinWidth = 8,
            MaxWidth = 8,
            IsReadOnly = true,
            CanUserResize = false,
            CanUserReorder = false,
            CanUserSort = false,
            CellTemplate = new FuncDataTemplate<object>((_, _) =>
                new Border
                {
                    Background = brush,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    Margin = new Thickness(1, 0)
                })
        };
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

        // Layout: [Addr Name Value Fmt][|][Addr Name Value Fmt]…
        // Separators sit at indices where columnIndex % 5 == 4.
        if (columnIndex % 5 == 4)
        {
            return;
        }

        var group = columnIndex / 5;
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
