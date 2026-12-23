using CommunityToolkit.Mvvm.ComponentModel;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

public partial class RegisterCellViewModel : ViewModelBase
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _displayValue = "—";
    [ObservableProperty] private string _foregroundHex = string.Empty;
    [ObservableProperty] private string _backgroundHex = string.Empty;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private double _scale = 1;
    [ObservableProperty] private double _offset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormatAbbrev))]
    private DisplayFormat _format;

    [ObservableProperty] private bool _isSelected;

    public RegisterCellViewModel(RegisterCell cell)
    {
        Cell = cell;
        SyncFromModel();
    }

    public RegisterCell Cell { get; }

    public ushort Address => Cell.Address;

    public string AddressDisplay => Cell.Address.ToString();

    public string FormatAbbrev =>
        Cell.IsGroupContinuation ? string.Empty : DisplayFormatNames.Abbreviate(Format);

    partial void OnNameChanged(string value) => Cell.Name = value;

    partial void OnBackgroundHexChanged(string value) => Cell.BackgroundHex = value ?? string.Empty;

    public void SyncFromModel()
    {
        Name = Cell.Name;
        DisplayValue = Cell.DisplayValue;
        ForegroundHex = Cell.ForegroundHex;
        BackgroundHex = Cell.BackgroundHex ?? string.Empty;
        HasError = Cell.HasError;
        Format = Cell.Format;
        Scale = Cell.Scale;
        Offset = Cell.Offset;
        OnPropertyChanged(nameof(AddressDisplay));
        OnPropertyChanged(nameof(FormatAbbrev));
    }
}
