using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using ModbusMonitor.Simulator.ViewModels;
using NModbus.Data;

namespace ModbusMonitor.Simulator.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Opened += (_, _) => FitToWorkingArea();
    }

    private void FitToWorkingArea()
    {
        const double preferredWidth = 1240;
        const double preferredHeight = 980;
        const double margin = 24;

        var scaling = RenderScaling <= 0 ? 1 : RenderScaling;
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null)
        {
            Width = preferredWidth;
            Height = preferredHeight;
            return;
        }

        var work = screen.WorkingArea;
        var maxWidth = Math.Max(MinWidth, work.Width / scaling - margin);
        var maxHeight = Math.Max(MinHeight, work.Height / scaling - margin);
        Width = Math.Min(preferredWidth, maxWidth);
        Height = Math.Min(preferredHeight, maxHeight);

        var pixelWidth = (int)Math.Round(Width * scaling);
        var pixelHeight = (int)Math.Round(Height * scaling);
        var x = Position.X;
        var y = Position.Y;
        if (x + pixelWidth > work.X + work.Width)
        {
            x = work.X + work.Width - pixelWidth;
        }

        if (y + pixelHeight > work.Y + work.Height)
        {
            y = work.Y + work.Height - pixelHeight;
        }

        if (x < work.X)
        {
            x = work.X;
        }

        if (y < work.Y)
        {
            y = work.Y;
        }

        Position = new PixelPoint(x, y);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.DataStoreRefreshed -= OnDataStoreRefreshed;
            vm.DataStoreRefreshed += OnDataStoreRefreshed;
        }
    }

    private void OnDataStoreRefreshed(object? sender, SlaveDataStore store)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (vm.IsRunning)
            {
                RefreshFromStore(vm, store);
            }
        });
    }

    private static void RefreshFromStore(MainViewModel vm, SlaveDataStore store)
    {
        for (var i = 0; i < vm.HoldingRegisters.Count; i++)
        {
            vm.HoldingRegisters[i].Value = store.HoldingRegisters.ReadPoints((ushort)i, 1)[0];
        }

        for (var i = 0; i < vm.InputRegisters.Count; i++)
        {
            vm.InputRegisters[i].Value = store.InputRegisters.ReadPoints((ushort)i, 1)[0];
        }

        for (var i = 0; i < vm.Coils.Count; i++)
        {
            vm.Coils[i].Value = store.CoilDiscretes.ReadPoints((ushort)i, 1)[0];
        }

        for (var i = 0; i < vm.DiscreteInputs.Count; i++)
        {
            vm.DiscreteInputs[i].Value = store.CoilInputs.ReadPoints((ushort)i, 1)[0];
        }
    }
}