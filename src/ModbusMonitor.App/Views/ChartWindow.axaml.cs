using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using ModbusMonitor.App.ViewModels;
using ModbusMonitor.Core.Charting;

namespace ModbusMonitor.App.Views;

public partial class ChartWindow : Window
{
    private static readonly IBrush[] Palette =
    [
        Brushes.SteelBlue,
        Brushes.DarkOrange,
        Brushes.SeaGreen,
        Brushes.Crimson,
        Brushes.MediumPurple,
        Brushes.Teal,
        Brushes.SaddleBrown,
        Brushes.DodgerBlue,
        Brushes.OliveDrab,
        Brushes.DeepPink,
        Brushes.SlateGray,
        Brushes.Gold
    ];

    private ChartViewModel? _vm;

    public ChartWindow()
    {
        InitializeComponent();
        PlotCanvas.SizeChanged += (_, _) => Redraw();
    }

    public ChartWindow(ChartViewModel viewModel) : this()
    {
        _vm = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += (_, _) => Close();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ChartViewModel.Revision))
            {
                Dispatcher.UIThread.Post(Redraw);
            }
        };
        Closed += (_, _) => viewModel.DisposeHandlers();
    }

    private void Redraw()
    {
        PlotCanvas.Children.Clear();
        if (_vm is null)
        {
            return;
        }

        var width = PlotCanvas.Bounds.Width;
        var height = PlotCanvas.Bounds.Height;
        if (width < 10 || height < 10)
        {
            return;
        }

        var margin = 28.0;
        var plotWidth = Math.Max(10, width - margin * 2);
        var plotHeight = Math.Max(10, height - margin * 2);

        PlotCanvas.Children.Add(new Rectangle
        {
            Width = plotWidth,
            Height = plotHeight,
            Stroke = Brushes.Gray,
            StrokeThickness = 1,
            Fill = Brushes.White,
            [Canvas.LeftProperty] = margin,
            [Canvas.TopProperty] = margin
        });

        var series = _vm.SeriesSet.Series;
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

        if (maxPoints < 2 || max <= min)
        {
            max = min + 1;
        }

        for (var gi = 1; gi < 4; gi++)
        {
            var y = margin + plotHeight * gi / 4.0;
            PlotCanvas.Children.Add(new Line
            {
                StartPoint = new Point(margin, y),
                EndPoint = new Point(margin + plotWidth, y),
                Stroke = Brushes.Gainsboro,
                StrokeThickness = 1
            });
        }

        for (var index = 0; index < series.Count; index++)
        {
            var buffer = series[index];
            var points = buffer.Snapshot();
            if (points.Length < 2)
            {
                continue;
            }

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                for (var i = 0; i < points.Length; i++)
                {
                    var x = margin + i * (plotWidth / Math.Max(1, maxPoints - 1));
                    var y = margin + plotHeight - ((points[i] - min) / (max - min) * plotHeight);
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
                StrokeThickness = 2,
                Fill = null
            });
        }
    }
}
