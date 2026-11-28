namespace ModbusMonitor.App.Simulator.ViewModels;

public sealed class GraphSeriesOption : SimulatorViewModelBase
{
    private bool _isSelected;

    public GraphSeriesOption(string key, string title, int address, bool holding)
    {
        Key = key;
        Title = title;
        Address = address;
        IsHolding = holding;
    }

    public string Key { get; }
    public string Title { get; }
    public int Address { get; }
    public bool IsHolding { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
