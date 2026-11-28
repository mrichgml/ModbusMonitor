using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

/// <summary>
/// Advanced poll options only — core slave/address/scan fields live on the document panel.
/// </summary>
public partial class PollDefinitionEditorViewModel : ViewModelBase
{
    private readonly PollDefinition _baseline;

    public PollDefinitionEditorViewModel(PollDefinition definition)
    {
        _baseline = definition.Clone();
        DisableOnError = definition.DisableOnError;
        UsePlcAddresses = definition.UsePlcAddresses;
        DefaultDisplayFormat = definition.DefaultDisplayFormat;
        Rows = definition.Rows;
    }

    public Array DisplayFormats { get; } = Enum.GetValues(typeof(DisplayFormat));

    [ObservableProperty] private bool _disableOnError;
    [ObservableProperty] private bool _usePlcAddresses;
    [ObservableProperty] private DisplayFormat _defaultDisplayFormat = DisplayFormat.Unsigned16;
    [ObservableProperty] private decimal _rows = 10;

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
        definition.DefaultDisplayFormat = DefaultDisplayFormat;
        definition.Rows = (int)Rows;
        return definition;
    }
}
