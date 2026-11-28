using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;

namespace ModbusMonitor.App.ViewModels;

public partial class CellPropertiesViewModel : ViewModelBase
{
    public CellPropertiesViewModel(RegisterCellViewModel cell)
    {
        Address = cell.Address;
        Name = cell.Name;
        Format = cell.Format;
        Scale = (decimal)cell.Cell.Scale;
        Offset = (decimal)cell.Cell.Offset;
    }

    public IReadOnlyList<DisplayFormat> Formats { get; } = DisplayFormatNames.AllNonBoolean;

    public ushort Address { get; }

    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private DisplayFormat _format = DisplayFormat.Unsigned16;
    [ObservableProperty] private decimal _scale = 1;
    [ObservableProperty] private decimal _offset;

    public event EventHandler<bool>? CloseRequested;

    [RelayCommand]
    private void Accept() => CloseRequested?.Invoke(this, true);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public void Apply(RegisterCellViewModel cell)
    {
        cell.Name = Name ?? string.Empty;
        cell.Cell.Name = cell.Name;
        cell.Format = Format;
        cell.Cell.Format = Format;
        cell.Cell.Scale = (double)Scale;
        cell.Cell.Offset = (double)Offset;
        cell.Scale = cell.Cell.Scale;
        cell.Offset = cell.Cell.Offset;
        cell.SyncFromModel();
    }
}
