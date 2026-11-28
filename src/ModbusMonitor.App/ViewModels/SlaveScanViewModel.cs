using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Scanning;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.App.ViewModels;

public partial class SlaveScanViewModel : ViewModelBase
{
    private readonly IModbusSession _session;
    private readonly ModbusScanner _scanner = new();
    private CancellationTokenSource? _cts;

    public SlaveScanViewModel(IModbusSession session, ModbusFunction function, ushort address)
    {
        _session = session;
        Function = function;
        Address = address;
    }

    public IReadOnlyList<ModbusFunction> ReadFunctions { get; } =
    [
        ModbusFunction.ReadCoils,
        ModbusFunction.ReadDiscreteInputs,
        ModbusFunction.ReadHoldingRegisters,
        ModbusFunction.ReadInputRegisters
    ];

    public ObservableCollection<SlaveScanHit> Results { get; } = [];

    [ObservableProperty] private decimal _startSlaveId = 1;
    [ObservableProperty] private decimal _endSlaveId = 10;
    [ObservableProperty] private ModbusFunction _function = ModbusFunction.ReadHoldingRegisters;
    [ObservableProperty] private decimal _address;
    [ObservableProperty] private decimal _quantity = 1;
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private int _okCount;
    [ObservableProperty] private int _failCount;

    public bool CanEdit => !IsScanning;

    partial void OnIsScanningChanged(bool value) => OnPropertyChanged(nameof(CanEdit));

    [RelayCommand]
    private async Task StartAsync()
    {
        if (IsScanning)
        {
            return;
        }

        Results.Clear();
        OkCount = 0;
        FailCount = 0;
        IsScanning = true;
        StatusText = "Scanning…";
        _cts = new CancellationTokenSource();

        try
        {
            var request = new SlaveScanRequest
            {
                StartSlaveId = (byte)Math.Clamp((int)StartSlaveId, 0, 255),
                EndSlaveId = (byte)Math.Clamp((int)EndSlaveId, 0, 255),
                Function = Function,
                Address = (ushort)Math.Clamp((int)Address, 0, 65535),
                Quantity = (ushort)Math.Clamp((int)Quantity, 1, 125)
            };

            var progress = new Progress<SlaveScanHit>(hit =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    Results.Add(hit);
                    if (hit.Success)
                    {
                        OkCount++;
                    }
                    else
                    {
                        FailCount++;
                    }

                    StatusText = $"Scanning… OK {OkCount} / Fail {FailCount}";
                });
            });

            await _scanner.ScanSlavesAsync(_session, request, progress, _cts.Token);
            StatusText = $"Done — OK {OkCount}, Fail {FailCount}";
        }
        catch (OperationCanceledException)
        {
            StatusText = $"Cancelled — OK {OkCount}, Fail {FailCount}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            IsScanning = false;
        }
    }

    [RelayCommand]
    private void Stop()
    {
        _cts?.Cancel();
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    public event EventHandler? CloseRequested;
}
