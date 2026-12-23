using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Display;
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
        LineColor = LineColorNameFromHex(cell.BackgroundHex);
        WatchValue = cell.Cell.WatchValue;
    }

    public IReadOnlyList<DisplayFormat> Formats { get; } = DisplayFormatNames.AllNonBoolean;

    public IReadOnlyList<string> LineColors { get; } =
        ["Default", .. RegisterLineColors.Presets.Select(p => p.Name)];

    public ushort Address { get; }

    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private DisplayFormat _format = DisplayFormat.Unsigned16;
    [ObservableProperty] private decimal _scale = 1;
    [ObservableProperty] private decimal _offset;
    [ObservableProperty] private string _lineColor = "Default";
    [ObservableProperty] private string _watchValue = string.Empty;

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
        cell.BackgroundHex = LineColorHexFromName(LineColor);
        var watch = WatchValue?.Trim() ?? string.Empty;
        cell.Cell.WatchValue = watch is "—" or "-" ? string.Empty : watch;
        cell.SyncFromModel();
    }

    private static string LineColorNameFromHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return "Default";
        }

        var match = RegisterLineColors.Presets.FirstOrDefault(p =>
            string.Equals(p.Hex, hex, StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrEmpty(match.Name) ? "Default" : match.Name;
    }

    private static string LineColorHexFromName(string? name)
    {
        var match = RegisterLineColors.Presets.FirstOrDefault(p =>
            string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrEmpty(match.Name) ? string.Empty : match.Hex;
    }
}
