namespace ModbusMonitor.App.Simulator.ViewModels;

public sealed class RegisterPointRowViewModel : SimulatorViewModelBase
{
    public int Address { get; init; }

    private ushort _value;

    public ushort Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                OnPropertyChanged(nameof(Hex));
            }
        }
    }

    public string Hex => $"0x{Value:X4}";
}

public sealed class CoilPointRowViewModel : SimulatorViewModelBase
{
    public int Address { get; init; }

    private bool _value;

    public bool Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }
}