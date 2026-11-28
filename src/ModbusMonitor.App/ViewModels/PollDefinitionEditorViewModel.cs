using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

public partial class PollDefinitionEditorViewModel : ViewModelBase
{
    public PollDefinitionEditorViewModel(PollDefinition definition)
    {
        SlaveId = definition.SlaveId;
        Address = definition.Address;
        Quantity = definition.Quantity;
        Function = definition.Function;
        ScanRateMs = definition.ScanRateMs;
        PollingEnabled = definition.PollingEnabled;
        DisableOnError = definition.DisableOnError;
        UsePlcAddresses = definition.UsePlcAddresses;
        DefaultDisplayFormat = definition.DefaultDisplayFormat;
        Rows = definition.Rows;
    }

    public IReadOnlyList<ModbusFunction> ReadFunctions { get; } =
    [
        ModbusFunction.ReadCoils,
        ModbusFunction.ReadDiscreteInputs,
        ModbusFunction.ReadHoldingRegisters,
        ModbusFunction.ReadInputRegisters
    ];

    public Array DisplayFormats { get; } = Enum.GetValues(typeof(DisplayFormat));

    // NumericUpDown binds decimal/double-friendly values.
    [ObservableProperty] private decimal _slaveId = 1;
    [ObservableProperty] private decimal _address;
    [ObservableProperty] private decimal _quantity = 10;
    [ObservableProperty] private ModbusFunction _function = ModbusFunction.ReadHoldingRegisters;
    [ObservableProperty] private decimal _scanRateMs = 1000;
    [ObservableProperty] private bool _pollingEnabled = true;
    [ObservableProperty] private bool _disableOnError;
    [ObservableProperty] private bool _usePlcAddresses;
    [ObservableProperty] private DisplayFormat _defaultDisplayFormat = DisplayFormat.Unsigned16;
    [ObservableProperty] private decimal _rows = 10;
    [ObservableProperty] private bool _dialogResult;

    [RelayCommand]
    private void Accept() => DialogResult = true;

    [RelayCommand]
    private void Cancel() => DialogResult = false;

    public PollDefinition ToDefinition() => new()
    {
        SlaveId = (byte)SlaveId,
        Address = (ushort)Address,
        Quantity = (ushort)Quantity,
        Function = Function,
        ScanRateMs = (int)ScanRateMs,
        PollingEnabled = PollingEnabled,
        DisableOnError = DisableOnError,
        UsePlcAddresses = UsePlcAddresses,
        DefaultDisplayFormat = DefaultDisplayFormat,
        Rows = (int)Rows
    };
}
