namespace ModbusMonitor.App.ViewModels;

public sealed class RegisterSlotViewModel : ViewModelBase
{
    public RegisterSlotViewModel(RegisterCellViewModel? cell)
    {
        Cell = cell;
    }

    public RegisterCellViewModel? Cell { get; }

    public bool HasCell => Cell is not null;

    public bool IsEmpty => Cell is null;
}
