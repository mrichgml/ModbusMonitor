using System.Collections.ObjectModel;
using System.IO.Ports;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.App.ViewModels;

public partial class ConnectionEditorViewModel : ViewModelBase
{
    public ConnectionEditorViewModel(ConnectionSettings settings)
    {
        DisplayName = settings.DisplayName;
        ConnectionType = settings.ConnectionType;
        Host = settings.Host;
        Port = settings.Port;
        ConnectTimeoutMs = settings.ConnectTimeoutMs;
        PortName = settings.PortName;
        BaudRate = settings.BaudRate;
        DataBits = settings.DataBits;
        Parity = settings.Parity;
        StopBits = settings.StopBits;
        ResponseTimeoutMs = settings.ResponseTimeoutMs;
        DelayBetweenPollsMs = settings.DelayBetweenPollsMs;
        RtsEnable = settings.RtsEnable;
        DtrEnable = settings.DtrEnable;
        RefreshPorts();
    }

    public Array ConnectionTypes { get; } = Enum.GetValues(typeof(ConnectionType));

    public Array Parities { get; } = Enum.GetValues(typeof(Parity));

    public Array StopBitsValues { get; } = Enum.GetValues(typeof(StopBits));

    public ObservableCollection<string> SerialPorts { get; } = [];

    public int[] BaudRates { get; } = [1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];

    [ObservableProperty] private string _displayName = "Connection";
    [ObservableProperty] private ConnectionType _connectionType;
    [ObservableProperty] private string _host = "127.0.0.1";
    [ObservableProperty] private decimal _port = 502;
    [ObservableProperty] private decimal _connectTimeoutMs = 1000;
    [ObservableProperty] private string _portName = "COM1";
    [ObservableProperty] private int _baudRate = 9600;
    [ObservableProperty] private decimal _dataBits = 8;
    [ObservableProperty] private Parity _parity = Parity.None;
    [ObservableProperty] private StopBits _stopBits = StopBits.One;
    [ObservableProperty] private decimal _responseTimeoutMs = 1000;
    [ObservableProperty] private decimal _delayBetweenPollsMs = 20;
    [ObservableProperty] private bool _rtsEnable;
    [ObservableProperty] private bool _dtrEnable;
    [ObservableProperty] private bool _dialogResult;

    public bool IsSerial => ConnectionType is ConnectionType.SerialRtu or ConnectionType.SerialAscii;

    public bool IsEthernet => !IsSerial;

    partial void OnConnectionTypeChanged(ConnectionType value)
    {
        OnPropertyChanged(nameof(IsSerial));
        OnPropertyChanged(nameof(IsEthernet));
    }

    [RelayCommand]
    private void RefreshPorts()
    {
        SerialPorts.Clear();
        foreach (var name in SerialPort.GetPortNames().OrderBy(n => n))
        {
            SerialPorts.Add(name);
        }

        if (SerialPorts.Count > 0 && !SerialPorts.Contains(PortName))
        {
            PortName = SerialPorts[0];
        }
    }

    [RelayCommand]
    private void Accept() => DialogResult = true;

    [RelayCommand]
    private void Cancel() => DialogResult = false;

    public ConnectionSettings ToSettings() => new()
    {
        DisplayName = DisplayName,
        ConnectionType = ConnectionType,
        Host = Host,
        Port = (int)Port,
        ConnectTimeoutMs = (int)ConnectTimeoutMs,
        PortName = PortName,
        BaudRate = BaudRate,
        DataBits = (int)DataBits,
        Parity = Parity,
        StopBits = StopBits,
        ResponseTimeoutMs = (int)ResponseTimeoutMs,
        DelayBetweenPollsMs = (int)DelayBetweenPollsMs,
        RtsEnable = RtsEnable,
        DtrEnable = DtrEnable
    };
}
