using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using ModbusMonitor.App.Simulator.ViewModels;
using ModbusMonitor.Simulator.Core.Patterns;
using NModbus.Data;

namespace ModbusMonitor.App.Simulator.Views;

public partial class SimulatorDocumentView : UserControl
{
    private static readonly IBrush[] Palette =
    [
        Brushes.SteelBlue, Brushes.DarkOrange, Brushes.SeaGreen, Brushes.Crimson,
        Brushes.MediumPurple, Brushes.Teal, Brushes.DodgerBlue, Brushes.DeepPink
    ];

    private SimulatorViewModel? _vm;

    public SimulatorDocumentView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => Detach();
        PlotCanvas.SizeChanged += (_, _) => RedrawGraph();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();
        _vm = DataContext as SimulatorViewModel;
        if (_vm is null)
        {
            return;
        }

        _vm.DataStoreRefreshed += OnDataStoreRefreshed;
        _vm.PropertyChanged += OnVmPropertyChanged;
        RedrawGraph();
    }

    private void Detach()
    {
        if (_vm is null)
        {
            return;
        }

        _vm.DataStoreRefreshed -= OnDataStoreRefreshed;
        _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = null;
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SimulatorViewModel.GraphRevision))
        {
            Dispatcher.UIThread.Post(RedrawGraph);
        }
    }

    private async void OnConfigureHoldingPattern(object? sender, RoutedEventArgs e) =>
        await ConfigurePatternAsync(HoldingGrid, isHolding: true);

    private async void OnConfigureInputPattern(object? sender, RoutedEventArgs e) =>
        await ConfigurePatternAsync(InputGrid, isHolding: false);

    private void OnClearHoldingPattern(object? sender, RoutedEventArgs e) =>
        ClearPattern(HoldingGrid, isHolding: true);

    private void OnClearInputPattern(object? sender, RoutedEventArgs e) =>
        ClearPattern(InputGrid, isHolding: false);

    private async Task ConfigurePatternAsync(DataGrid grid, bool isHolding)
    {
        if (_vm is null)
        {
            return;
        }

        var addresses = GetSelectedAddresses(grid);
        var draft = _vm.PrepareRuleForSelection(addresses, isHolding);
        if (draft is null)
        {
            return;
        }

        var owner = TopLevel.GetTopLevel(this) as Window;
        if (owner is null)
        {
            return;
        }

        var editor = new PatternConfigViewModel(draft, _vm.PatternKinds, _vm.JumpPatternKinds);
        var window = new PatternConfigWindow(editor);
        if (await window.ShowDialog<bool>(owner))
        {
            _vm.UpsertPatternRule(draft);
        }
    }

    private void ClearPattern(DataGrid grid, bool isHolding)
    {
        _vm?.ClearPatternsForAddresses(GetSelectedAddresses(grid), isHolding);
    }

    private static IReadOnlyList<int> GetSelectedAddresses(DataGrid grid)
    {
        var selected = grid.SelectedItems
            .OfType<RegisterPointRowViewModel>()
            .Select(r => r.Address)
            .ToList();

        if (selected.Count == 0 && grid.SelectedItem is RegisterPointRowViewModel row)
        {
            selected.Add(row.Address);
        }

        return selected;
    }

    private void OnDataStoreRefreshed(object? sender, SlaveDataStore store)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_vm is null || !_vm.IsRunning)
            {
                return;
            }

            for (var i = 0; i < _vm.HoldingRegisters.Count; i++)
            {
                _vm.HoldingRegisters[i].Value = store.HoldingRegisters.ReadPoints((ushort)i, 1)[0];
            }

            for (var i = 0; i < _vm.InputRegisters.Count; i++)
            {
                _vm.InputRegisters[i].Value = store.InputRegisters.ReadPoints((ushort)i, 1)[0];
            }

            for (var i = 0; i < _vm.Coils.Count; i++)
            {
                _vm.Coils[i].Value = store.CoilDiscretes.ReadPoints((ushort)i, 1)[0];
            }

            for (var i = 0; i < _vm.DiscreteInputs.Count; i++)
            {
                _vm.DiscreteInputs[i].Value = store.CoilInputs.ReadPoints((ushort)i, 1)[0];
            }
        });
    }

    private void RedrawGraph()
    {
        PlotCanvas.Children.Clear();
        if (_vm is null)
        {
            return;
        }

        var width = PlotCanvas.Bounds.Width;
        var height = PlotCanvas.Bounds.Height;
        if (width < 20 || height < 20)
        {
            return;
        }

        var margin = 28.0;
        var plotW = Math.Max(10, width - margin * 2);
        var plotH = Math.Max(10, height - margin * 2);
        PlotCanvas.Children.Add(new Rectangle
        {
            Width = plotW,
            Height = plotH,
            Stroke = Brushes.Gray,
            StrokeThickness = 1,
            Fill = Brushes.White,
            [Canvas.LeftProperty] = margin,
            [Canvas.TopProperty] = margin
        });

        var series = _vm.GraphOptions
            .Where(o => o.IsSelected)
            .Select(o => _vm.GraphSeries.FirstOrDefault(s => s.Key == o.Key))
            .Where(s => s is not null)
            .Cast<SeriesRingBuffer>()
            .ToList();

        if (series.Count == 0)
        {
            return;
        }

        double min = double.MaxValue, max = double.MinValue;
        var maxPoints = 1;
        foreach (var s in series)
        {
            var range = s.Range();
            min = Math.Min(min, range.Min);
            max = Math.Max(max, range.Max);
            maxPoints = Math.Max(maxPoints, s.Count);
        }

        if (maxPoints < 2)
        {
            return;
        }

        if (max <= min)
        {
            max = min + 1;
        }

        for (var gi = 1; gi < 4; gi++)
        {
            var y = margin + plotH * gi / 4;
            PlotCanvas.Children.Add(new Line
            {
                StartPoint = new Point(margin, y),
                EndPoint = new Point(margin + plotW, y),
                Stroke = Brushes.LightGray,
                StrokeThickness = 1
            });
        }

        for (var index = 0; index < series.Count; index++)
        {
            var points = series[index].Snapshot();
            if (points.Length < 2)
            {
                continue;
            }

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                for (var i = 0; i < points.Length; i++)
                {
                    var x = margin + i * (plotW / Math.Max(1, maxPoints - 1));
                    var y = margin + plotH - ((points[i] - min) / (max - min) * plotH);
                    var pt = new Point(x, y);
                    if (i == 0)
                    {
                        ctx.BeginFigure(pt, false);
                    }
                    else
                    {
                        ctx.LineTo(pt);
                    }
                }

                ctx.EndFigure(false);
            }

            PlotCanvas.Children.Add(new Avalonia.Controls.Shapes.Path
            {
                Data = geometry,
                Stroke = Palette[index % Palette.Length],
                StrokeThickness = 2
            });
        }
    }
}
