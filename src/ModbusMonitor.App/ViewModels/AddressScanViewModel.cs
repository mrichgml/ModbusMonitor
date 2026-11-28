using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Scanning;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.App.ViewModels;

public partial class AddressScanViewModel : ViewModelBase
{
    private readonly IModbusSession _session;
    private readonly ModbusScanner _scanner = new();
    private CancellationTokenSource? _cts;

    public AddressScanViewModel(IModbusSession session, byte slaveId, ModbusFunction function, ushort startAddress)
    {
        _session = session;
        SlaveId = slaveId;
        Function = function is ModbusFunction.ReadCoils or ModbusFunction.ReadDiscreteInputs
            or ModbusFunction.ReadHoldingRegisters or ModbusFunction.ReadInputRegisters
            ? function
            : ModbusFunction.ReadHoldingRegisters;
        StartAddress = startAddress;
        EndAddress = (ushort)Math.Min(startAddress + 20, ushort.MaxValue);
    }

    public IReadOnlyList<ModbusFunction> ReadFunctions { get; } =
    [
        ModbusFunction.ReadCoils,
        ModbusFunction.ReadDiscreteInputs,
        ModbusFunction.ReadHoldingRegisters,
        ModbusFunction.ReadInputRegisters
    ];

    public ObservableCollection<AddressScanHit> Results { get; } = [];

    [ObservableProperty] private decimal _slaveId = 1;
    [ObservableProperty] private ModbusFunction _function = ModbusFunction.ReadHoldingRegisters;
    [ObservableProperty] private decimal _startAddress;
    [ObservableProperty] private decimal _endAddress = 20;
    [ObservableProperty] private decimal _quantityPerRead = 1;
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private int _okCount;
    [ObservableProperty] private int _failCount;

    public bool CanEditSettings => !IsScanning;

    partial void OnIsScanningChanged(bool value) => OnPropertyChanged(nameof(CanEditSettings));

    [RelayCommand]
    private async Task StartScanAsync()
    {
        if (IsScanning)
        {
            return;
        }

        if (EndAddress < StartAddress)
        {
            StatusText = "End address must be >= start address.";
            return;
        }

        Results.Clear();
        OkCount = 0;
        FailCount = 0;
        IsScanning = true;
        StatusText = "Scanning…";
        _cts = new CancellationTokenSource();

        var request = new AddressScanRequest
        {
            SlaveId = (byte)SlaveId,
            Function = Function,
            StartAddress = (ushort)StartAddress,
            EndAddress = (ushort)EndAddress,
            QuantityPerRead = (ushort)Math.Clamp((int)QuantityPerRead, 1, 125)
        };

        var progress = new Progress<AddressScanHit>(hit =>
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

                StatusText = $"Scanned {Results.Count} — OK {OkCount}, Fail {FailCount}";
            });
        });

        try
        {
            await _scanner.ScanAddressesAsync(_session, request, progress, _cts.Token);
            StatusText = $"Done — OK {OkCount}, Fail {FailCount}";
        }
        catch (OperationCanceledException)
        {
            StatusText = $"Stopped — OK {OkCount}, Fail {FailCount}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _cts.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void StopScan() => _cts?.Cancel();

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    public event EventHandler? CloseRequested;
}
