namespace ModbusMonitor.App.Simulator.ViewModels;

public sealed class RegisterPointRowViewModel : SimulatorViewModelBase
{
    public int Address { get; init; }

    private ushort _value;
    private string _patternLabel = "—";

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

    /// <summary>Which pattern rule covers this address, if any.</summary>
    public string PatternLabel
    {
        get => _patternLabel;
        set => SetProperty(ref _patternLabel, value);
    }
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