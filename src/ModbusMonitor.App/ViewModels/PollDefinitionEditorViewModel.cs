using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

/// <summary>
/// Advanced poll options only — core slave/address/scan/columns fields live on the document panel.
/// </summary>
public partial class PollDefinitionEditorViewModel : ViewModelBase
{
    private readonly PollDefinition _baseline;

    public PollDefinitionEditorViewModel(PollDefinition definition)
    {
        _baseline = definition.Clone();
        DisableOnError = definition.DisableOnError;
        UsePlcAddresses = definition.UsePlcAddresses;
        AddressMode = definition.AddressMode;
        DefaultDisplayFormat = definition.DefaultDisplayFormat;
    }

    public Array DisplayFormats { get; } = Enum.GetValues(typeof(DisplayFormat));

    public Array AddressModes { get; } = Enum.GetValues(typeof(RegisterAddressMode));

    [ObservableProperty] private bool _disableOnError;
    [ObservableProperty] private bool _usePlcAddresses;
    [ObservableProperty] private RegisterAddressMode _addressMode = RegisterAddressMode.Standard;
    [ObservableProperty] private DisplayFormat _defaultDisplayFormat = DisplayFormat.Unsigned16;

    partial void OnAddressModeChanged(RegisterAddressMode value)
    {
        if (value != RegisterAddressMode.EnronDaniel)
        {
            return;
        }

        // Enron/Daniel values are 32-bit; nudge 16-bit defaults to float.
        if (RegisterFormatterRegistersRequired(DefaultDisplayFormat) < 2)
        {
            DefaultDisplayFormat = DisplayFormat.Float32BigEndian;
        }
    }

    private static int RegisterFormatterRegistersRequired(DisplayFormat format) =>
        ModbusMonitor.Core.Formatting.RegisterFormatter.RegistersRequired(format);

    public event EventHandler<bool>? CloseRequested;

    [RelayCommand]
    private void Accept() => CloseRequested?.Invoke(this, true);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public PollDefinition ToDefinition()
    {
        var definition = _baseline.Clone();
        definition.DisableOnError = DisableOnError;
        definition.UsePlcAddresses = UsePlcAddresses;
        definition.AddressMode = AddressMode;
        definition.DefaultDisplayFormat = DefaultDisplayFormat;
        return definition;
    }
}
