using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using ModbusMonitor.App.Converters;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Formatting;

namespace ModbusMonitor.App.Views;

public partial class PollDocumentView : UserControl
{
    private PollDocumentViewModel? _document;
    private bool _fillDragging;
    private RegisterGridFillField _fillField;
    private int _fillSourceIndex = -1;
    private int _fillDestIndex = -1;
    private DataGridCell? _fillSourceCell;
    private DataGridCell? _fillDestCell;

    /// <summary>Minimum register-table strip that must stay visible above the traffic pane.</summary>
    public const double RegisterTableMinHeight = 140;

    public PollDocumentView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => Detach();
    }

    /// <summary>
    /// Height needed for connection/poll-definition card, toolbar, and a usable table strip.
    /// </summary>
    public double GetProtectedContentHeight()
    {
        var card = MeasureControlHeight(PollDefinitionCard, fallback: 320);
        var toolbar = MeasureControlHeight(PollToolbar, fallback: 40);
        // UserControl margin (8+8) + card/toolbar margins
        const double margins = 28;
        return card + toolbar + RegisterTableMinHeight + margins;
    }

    private static double MeasureControlHeight(Control? control, double fallback)
    {
        if (control is null)
        {
            return fallback;
        }

        // DesiredSize is the content need; Bounds may already be clipped by a short parent.
        var width = control.Bounds.Width > 1 ? control.Bounds.Width : 900;
        control.Measure(new Size(width, double.PositiveInfinity));
        var desired = control.DesiredSize.Height;
        return desired > 1 ? desired : fallback;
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
        _document.WatchMatched += OnWatchMatched;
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
        _document.WatchMatched -= OnWatchMatched;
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
            RegisterGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Addr",
                Width = new DataGridLength(72),
                MinWidth = 56,
                IsReadOnly = true,
                CellTemplate = CreateHighlightTextTemplate(index, "AddressDisplay", editable: false, selectOnFocus: false)
            });
            RegisterGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Name",
                Width = new DataGridLength(88),
                MinWidth = 48,
                CellTemplate = CreateHighlightTextTemplate(index, "Name", editable: true, selectOnFocus: true)
            });
            RegisterGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Value",
                Width = new DataGridLength(120),
                MinWidth = 96,
                IsReadOnly = true,
                CellTemplate = CreateValueCellTemplate(index)
            });
            RegisterGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Fmt",
                Width = new DataGridLength(92),
                MinWidth = 76,
                IsReadOnly = true,
                CellTemplate = CreateHighlightTextTemplate(index, "FormatAbbrev", editable: false, selectOnFocus: false)
            });
        }
    }

    private FuncDataTemplate<object> CreateHighlightTextTemplate(
        int slotIndex,
        string property,
        bool editable,
        bool selectOnFocus) =>
        new((_, _) =>
        {
            var border = CreateHighlightBorder(slotIndex);
            if (editable)
            {
                var box = new TextBox
                {
                    BorderThickness = new Thickness(0),
                    Background = Brushes.Transparent,
                    Padding = new Thickness(4, 0),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    MinHeight = 0
                };
                box.Bind(TextBox.TextProperty,
                    new Binding($"Slots[{slotIndex}].Cell.{property}") { Mode = BindingMode.TwoWay });
                if (selectOnFocus)
                {
                    box.GotFocus += (_, _) => SelectSlotCell(box.DataContext, slotIndex);
                }

                border.Child = box;
            }
            else
            {
                var text = new TextBlock
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0)
                };
                text.Bind(TextBlock.TextProperty, new Binding($"Slots[{slotIndex}].Cell.{property}"));
                border.Child = text;
            }

            return border;
        });

    private void SelectSlotCell(object? dataContext, int slotIndex)
    {
        if (_document is null || dataContext is not RegisterRowViewModel row)
        {
            return;
        }

        if (slotIndex < 0 || slotIndex >= row.Slots.Count || row.Slots[slotIndex].Cell is not { } cell)
        {
            return;
        }

        _document.SelectCellCommand.Execute(cell);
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
            var border = CreateHighlightBorder(slotIndex);
            border.Child = text;
            return border;
        });

    private static Border CreateHighlightBorder(int slotIndex)
    {
        var border = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0)
        };
        border.Bind(
            Border.BackgroundProperty,
            new Binding($"Slots[{slotIndex}].Cell.BackgroundHex")
            {
                Converter = HexToBrushConverter.Instance,
                ConverterParameter = "transparent"
            });
        return border;
    }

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

        PositionFillHandle();
    }

    private void OnRegisterGridLayoutUpdated(object? sender, EventArgs e)
    {
        if (!_fillDragging)
        {
            PositionFillHandle();
        }
    }

    private void PositionFillHandle()
    {
        if (FillHandle is null || _fillDragging)
        {
            return;
        }

        var field = GetFillField(RegisterGrid.CurrentColumn);
        var cell = FindCurrentDataGridCell();
        if (field is null || cell is null)
        {
            FillHandle.IsVisible = false;
            return;
        }

        var bottomRight = cell.TranslatePoint(new Point(cell.Bounds.Width, cell.Bounds.Height), RegisterGridHost);
        if (bottomRight is null)
        {
            FillHandle.IsVisible = false;
            return;
        }

        FillHandle.Margin = new Thickness(bottomRight.Value.X - 5, bottomRight.Value.Y - 5, 0, 0);
        FillHandle.IsVisible = true;
    }

    private void OnFillHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (_document is null || !e.GetCurrentPoint(FillHandle).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var field = GetFillField(RegisterGrid.CurrentColumn);
        var sourceCell = FindCurrentDataGridCell();
        if (field is null || sourceCell is null || _document.SelectedCell is null)
        {
            return;
        }

        _fillDragging = true;
        _fillField = field.Value;
        _fillSourceIndex = _document.SelectedCell.Cell.Index;
        _fillDestIndex = _fillSourceIndex;
        _fillSourceCell = sourceCell;
        _fillDestCell = sourceCell;
        e.Pointer.Capture(FillHandle);
        e.Handled = true;
        UpdateFillHighlight();
    }

    private void OnFillHandleMoved(object? sender, PointerEventArgs e)
    {
        if (!_fillDragging || _document is null)
        {
            return;
        }

        var hit = RegisterGrid.InputHitTest(e.GetPosition(RegisterGrid));
        if (hit is Visual visual &&
            TryGetCellFromVisual(visual, out var gridCell, out var row, out var group) &&
            group >= 0 &&
            group < row.Slots.Count &&
            row.Slots[group].Cell is { } dest)
        {
            _fillDestIndex = dest.Cell.Index;
            _fillDestCell = gridCell;
            UpdateFillHighlight();
        }

        e.Handled = true;
    }

    private async void OnFillHandleReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_fillDragging || _document is null)
        {
            return;
        }

        // Copy before Capture(null): capture loss runs EndFillDrag and clears the indices.
        var sourceIndex = _fillSourceIndex;
        var destIndex = _fillDestIndex;
        var field = _fillField;
        EndFillDrag();
        e.Pointer.Capture(null);
        e.Handled = true;

        var columns = RegisterGridLayout.ClampColumns((int)_document.DisplayColumns);
        var targets = RegisterGridLayout.FillIndexes(sourceIndex, destIndex, _document.Cells.Count, columns);
        if (targets.Count == 0)
        {
            return;
        }

        var source = _document.Cells.FirstOrDefault(c => c.Cell.Index == sourceIndex);
        if (source is null)
        {
            return;
        }

        try
        {
            await _document.FillCellsAsync(source, targets, field);
        }
        catch (Exception ex)
        {
            _document.LastError = ex.Message;
        }
    }

    private void OnFillHandleCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndFillDrag();

    private void EndFillDrag()
    {
        _fillDragging = false;
        _fillSourceIndex = -1;
        _fillDestIndex = -1;
        _fillSourceCell = null;
        _fillDestCell = null;
        if (FillRangeHighlight is not null)
        {
            FillRangeHighlight.IsVisible = false;
        }

        PositionFillHandle();
    }

    private void UpdateFillHighlight()
    {
        if (FillRangeHighlight is null || _fillSourceCell is null)
        {
            return;
        }

        var dest = _fillDestCell ?? _fillSourceCell;
        var a = _fillSourceCell.TranslatePoint(default, RegisterGridHost);
        var b = dest.TranslatePoint(default, RegisterGridHost);
        if (a is null || b is null)
        {
            FillRangeHighlight.IsVisible = false;
            return;
        }

        var ax = a.Value.X;
        var ay = a.Value.Y;
        var bx = b.Value.X;
        var by = b.Value.Y;
        var x = Math.Min(ax, bx);
        var y = Math.Min(ay, by);
        var w = Math.Max(ax + _fillSourceCell.Bounds.Width, bx + dest.Bounds.Width) - x;
        var h = Math.Max(ay + _fillSourceCell.Bounds.Height, by + dest.Bounds.Height) - y;
        FillRangeHighlight.Margin = new Thickness(x, y, 0, 0);
        FillRangeHighlight.Width = Math.Max(0, w);
        FillRangeHighlight.Height = Math.Max(0, h);
        FillRangeHighlight.IsVisible = true;
    }

    private DataGridCell? FindCurrentDataGridCell()
    {
        var column = RegisterGrid.CurrentColumn;
        var rowItem = RegisterGrid.SelectedItem;
        if (column is null || rowItem is null)
        {
            return null;
        }

        var columnIndex = RegisterGrid.Columns.IndexOf(column);
        var rowControl = RegisterGrid.GetVisualDescendants()
            .OfType<DataGridRow>()
            .FirstOrDefault(r => Equals(r.DataContext, rowItem));
        if (rowControl is null || columnIndex < 0)
        {
            return null;
        }

        var cells = GetRowCells(rowControl);
        return columnIndex < cells.Count ? cells[columnIndex] : null;
    }

    private RegisterGridFillField? GetFillField(DataGridColumn? column)
    {
        if (column is null)
        {
            return null;
        }

        var index = RegisterGrid.Columns.IndexOf(column);
        if (index < 0)
        {
            return null;
        }

        return (index % 5) switch
        {
            1 => RegisterGridFillField.Name,
            2 => RegisterGridFillField.Value,
            3 => RegisterGridFillField.Format,
            _ => null
        };
    }

    private bool TryGetCellFromVisual(
        Visual visual,
        out DataGridCell gridCell,
        out RegisterRowViewModel row,
        out int group)
    {
        gridCell = null!;
        row = null!;
        group = -1;
        DataGridCell? cell = null;
        for (Visual? current = visual; current is not null; current = current.GetVisualParent())
        {
            if (current is DataGridCell match)
            {
                cell = match;
                break;
            }
        }

        if (cell is null || cell.DataContext is not RegisterRowViewModel rowVm)
        {
            return false;
        }

        var rowControl = cell.FindAncestorOfType<DataGridRow>();
        if (rowControl is null)
        {
            return false;
        }

        var columnIndex = GetRowCells(rowControl).FindIndex(c => ReferenceEquals(c, cell));
        if (columnIndex < 0 || columnIndex % 5 == 4)
        {
            return false;
        }

        gridCell = cell;
        row = rowVm;
        group = columnIndex / 5;
        return true;
    }

    private static List<DataGridCell> GetRowCells(DataGridRow row) =>
        row.GetVisualDescendants().OfType<DataGridCell>().ToList();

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

    private bool _watchDialogOpen;

    private async void OnWatchMatched(object? sender, RegisterWatchHit hit)
    {
        if (_watchDialogOpen || GetOwner() is not { } owner)
        {
            return;
        }

        _watchDialogOpen = true;
        try
        {
            var window = new WatchHitWindow(hit);
            await window.ShowDialog(owner);
        }
        finally
        {
            _watchDialogOpen = false;
        }
    }

    private async void OnWatchValue(object? sender, RoutedEventArgs e)
    {
        if (_document is null || GetOwner() is not { } owner || _document.SelectedCell is not { } selected)
        {
            return;
        }

        var address = (_document.GroupHead(selected) ?? selected).Address;
        var window = new WatchValueWindow(address, _document.CurrentWatchText());
        if (await window.ShowDialog<bool>(owner))
        {
            _document.SetWatchValue(window.Result);
        }
    }

    private void OnClearWatch(object? sender, RoutedEventArgs e) => _document?.SetWatchValue(string.Empty);

    private void OnRegisterGridPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_document is null || !e.GetCurrentPoint(RegisterGrid).Properties.IsRightButtonPressed)
        {
            return;
        }

        if (e.Source is not Visual visual ||
            !TryGetCellFromVisual(visual, out _, out var row, out var group) ||
            group < 0 ||
            group >= row.Slots.Count ||
            row.Slots[group].Cell is not { } cell)
        {
            return;
        }

        _document.SelectCellCommand.Execute(cell);
    }

    private void OnFormatFromContext(object? sender, RoutedEventArgs e)
    {
        if (_document is null ||
            sender is not MenuItem { Tag: string tag } ||
            !Enum.TryParse<DisplayFormat>(tag, out var format))
        {
            return;
        }

        _document.SetCellFormat(format);
    }

    private void OnColorSelectedLines(object? sender, RoutedEventArgs e)
    {
        if (_document is null || sender is not MenuItem item)
        {
            return;
        }

        var hex = item.Tag as string ?? string.Empty;
        var rows = RegisterGrid.SelectedItems.OfType<RegisterRowViewModel>().ToList();
        if (rows.Count == 0 && RegisterGrid.SelectedItem is RegisterRowViewModel current)
        {
            rows.Add(current);
        }

        var cells = rows
            .SelectMany(r => r.Slots)
            .Select(s => s.Cell)
            .OfType<RegisterCellViewModel>();
        _document.SetCellBackgrounds(cells, hex);
    }

    private void OnColorThisRegister(object? sender, RoutedEventArgs e)
    {
        if (_document?.SelectedCell is null || sender is not MenuItem item)
        {
            return;
        }

        _document.SetCellBackgrounds([_document.SelectedCell], item.Tag as string ?? string.Empty);
    }
}
