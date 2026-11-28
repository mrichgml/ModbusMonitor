using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

/// <summary>
/// Advanced connection options — transport/host/serial line settings live on the document panel.
/// </summary>
public partial class ConnectionEditorViewModel : ViewModelBase
{
    private readonly ConnectionSettings _baseline;

    public ConnectionEditorViewModel(ConnectionSettings settings)
    {
        _baseline = settings.Clone();
        ConnectTimeoutMs = settings.ConnectTimeoutMs;
        DelayBetweenPollsMs = settings.DelayBetweenPollsMs;
        IsSerial = settings.ConnectionType is ConnectionType.SerialRtu or ConnectionType.SerialAscii;
        Summary = settings.Summarize();
    }

    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEthernet))]
    private bool _isSerial;

    public bool IsEthernet => !IsSerial;

    [ObservableProperty] private decimal _connectTimeoutMs = 1000;
    [ObservableProperty] private decimal _delayBetweenPollsMs = 20;

    public event EventHandler<bool>? CloseRequested;

    [RelayCommand]
    private void Accept() => CloseRequested?.Invoke(this, true);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public ConnectionSettings ToSettings()
    {
        var settings = _baseline.Clone();
        settings.ConnectTimeoutMs = (int)ConnectTimeoutMs;
        settings.DelayBetweenPollsMs = (int)DelayBetweenPollsMs;
        return settings;
    }
}
