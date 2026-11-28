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