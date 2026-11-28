using CommunityToolkit.Mvvm.ComponentModel;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

public partial class RegisterCellViewModel : ViewModelBase
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _displayValue = "—";
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private DisplayFormat _format;

    public RegisterCellViewModel(RegisterCell cell)
    {
        Cell = cell;
        SyncFromModel();
    }

    public RegisterCell Cell { get; }

    public ushort Address => Cell.Address;

    public string AddressDisplay => Cell.Address.ToString();

    public void SyncFromModel()
    {
        Name = Cell.Name;
        DisplayValue = Cell.DisplayValue;
        HasError = Cell.HasError;
        Format = Cell.Format;
    }
}
