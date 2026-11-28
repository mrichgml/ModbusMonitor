using System.IO.Ports;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

/// <summary>
/// Advanced connection options — transport/host/port/baud live on the document panel.
/// </summary>
public partial class ConnectionEditorViewModel : ViewModelBase
{
    private readonly ConnectionSettings _baseline;

    public ConnectionEditorViewModel(ConnectionSettings settings)
    {
        _baseline = settings.Clone();
        DisplayName = settings.DisplayName;
        ConnectTimeoutMs = settings.ConnectTimeoutMs;
        DataBits = settings.DataBits;
        Parity = settings.Parity;
        StopBits = settings.StopBits;
        DelayBetweenPollsMs = settings.DelayBetweenPollsMs;
        RtsEnable = settings.RtsEnable;
        DtrEnable = settings.DtrEnable;
        IsSerial = settings.ConnectionType is ConnectionType.SerialRtu or ConnectionType.SerialAscii;
        Summary = settings.Summarize();
    }

    public Array Parities { get; } = Enum.GetValues(typeof(Parity));

    public Array StopBitsValues { get; } = Enum.GetValues(typeof(StopBits));

    [ObservableProperty] private string _displayName = "Connection";
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEthernet))]
    private bool _isSerial;

    public bool IsEthernet => !IsSerial;
    [ObservableProperty] private decimal _connectTimeoutMs = 1000;
    [ObservableProperty] private decimal _dataBits = 8;
    [ObservableProperty] private Parity _parity = Parity.None;
    [ObservableProperty] private StopBits _stopBits = StopBits.One;
    [ObservableProperty] private decimal _delayBetweenPollsMs = 20;
    [ObservableProperty] private bool _rtsEnable;
    [ObservableProperty] private bool _dtrEnable;

    public event EventHandler<bool>? CloseRequested;

    [RelayCommand]
    private void Accept() => CloseRequested?.Invoke(this, true);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public ConnectionSettings ToSettings()
    {
        var settings = _baseline.Clone();
        settings.DisplayName = DisplayName;
        settings.ConnectTimeoutMs = (int)ConnectTimeoutMs;
        settings.DataBits = (int)DataBits;
        settings.Parity = Parity;
        settings.StopBits = StopBits;
        settings.DelayBetweenPollsMs = (int)DelayBetweenPollsMs;
        settings.RtsEnable = RtsEnable;
        settings.DtrEnable = DtrEnable;
        return settings;
    }
}
