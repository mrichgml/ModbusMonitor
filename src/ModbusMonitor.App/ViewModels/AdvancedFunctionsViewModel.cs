using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.App.ViewModels;

public partial class AdvancedFunctionsViewModel : ViewModelBase
{
    private readonly IModbusSession _session;

    public AdvancedFunctionsViewModel(IModbusSession session, byte slaveId)
    {
        _session = session;
        SlaveId = slaveId;
    }

    public ObservableCollection<string> OutputLines { get; } = [];

    [ObservableProperty] private decimal _slaveId = 1;

    [ObservableProperty] private decimal _maskAddress;
    [ObservableProperty] private string _andMaskHex = "FFFF";
    [ObservableProperty] private string _orMaskHex = "0000";

    [ObservableProperty] private decimal _rwReadAddress;
    [ObservableProperty] private decimal _rwReadQuantity = 1;
    [ObservableProperty] private decimal _rwWriteAddress;
    [ObservableProperty] private string _rwWriteValues = "1,2,3";

    [ObservableProperty] private decimal _diagSubFunction;
    [ObservableProperty] private decimal _diagData;

    [ObservableProperty] private string _statusText = "Ready";

    public event EventHandler? CloseRequested;

    [RelayCommand]
    private async Task MaskWriteAsync()
    {
        try
        {
            var andMask = ParseHex(AndMaskHex);
            var orMask = ParseHex(OrMaskHex);
            await _session.MaskWriteRegisterAsync((byte)SlaveId, (ushort)MaskAddress, andMask, orMask);
            Append($"FC16 OK addr={MaskAddress} and={andMask:X4} or={orMask:X4}");
        }
        catch (Exception ex)
        {
            Append($"FC16 error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ReadWriteAsync()
    {
        try
        {
            var values = ParseUshorts(RwWriteValues);
            var result = await _session.ReadWriteMultipleRegistersAsync(
                (byte)SlaveId,
                (ushort)RwReadAddress,
                (ushort)Math.Clamp((int)RwReadQuantity, 1, 125),
                (ushort)RwWriteAddress,
                values);
            Append($"FC17 OK read=[{string.Join(",", result.Select(r => r.ToString("X4")))}]");
        }
        catch (Exception ex)
        {
            Append($"FC17 error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DiagnosticsAsync()
    {
        try
        {
            var result = await _session.DiagnosticsAsync((byte)SlaveId, (ushort)DiagSubFunction, (ushort)DiagData);
            Append($"FC08 OK data={result}");
        }
        catch (Exception ex)
        {
            Append($"FC08 error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeviceIdAsync()
    {
        try
        {
            var lines = await _session.ReadDeviceIdentificationAsync((byte)SlaveId);
            Append("FC43 Device identification:");
            foreach (var line in lines)
            {
                Append("  " + line);
            }
        }
        catch (Exception ex)
        {
            Append($"FC43 error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    private void Append(string line)
    {
        OutputLines.Insert(0, $"{DateTime.Now:HH:mm:ss} {line}");
        StatusText = line;
    }

    private static ushort ParseHex(string text)
    {
        text = text.Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        return ushort.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private static ushort[] ParseUshorts(string text) =>
        text.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part =>
            {
                if (part.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    return ushort.Parse(part[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                }

                return ushort.Parse(part, CultureInfo.InvariantCulture);
            })
            .ToArray();
}
