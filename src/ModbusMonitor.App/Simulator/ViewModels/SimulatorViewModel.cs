using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Simulator.Core;
using NModbus.Data;

namespace ModbusMonitor.App.Simulator.ViewModels;

public sealed partial class SimulatorViewModel : SimulatorViewModelBase, IAsyncDisposable
{
    private readonly ModbusSimulatorHost _host = new();
    private readonly SimulatorConfigStore _configStore = new();
    private readonly Func<SimulatorViewModel, SimulatorConfig, string?>? _conflictChecker;
    private CancellationTokenSource? _refreshCts;
    private Task? _refreshTask;
    private IDisposable? _serialLease;
    private int? _boundPort;

    public ObservableCollection<string> TransportOptions { get; } =
    [
        nameof(SimulatorTransport.Tcp),
        nameof(SimulatorTransport.Udp),
        nameof(SimulatorTransport.SerialRtu)
    ];

    public ObservableCollection<RegisterPointRowViewModel> HoldingRegisters { get; } = [];
    public ObservableCollection<RegisterPointRowViewModel> InputRegisters { get; } = [];
    public ObservableCollection<CoilPointRowViewModel> Coils { get; } = [];
    public ObservableCollection<CoilPointRowViewModel> DiscreteInputs { get; } = [];

    private string _selectedTransport = nameof(SimulatorTransport.Tcp);
    private string _listenAddress = "0.0.0.0";
    private int _port = 502;
    private byte _unitId = 1;
    private int _holdingRegisterCount = 100;
    private int _inputRegisterCount = 100;
    private int _coilCount = 100;
    private int _discreteInputCount = 100;
    private string _serialPortName = "COM1";
    private int _baudRate = 9600;
    private bool _isRunning;
    private bool _canEditTables = true;
    private string _statusText = "Stopped";
    private string? _errorText;
    private string _displayName = "Slave 1";
    private string _tabTitle = "Slave 1";
    private string _tabSubtitle = "TCP 0.0.0.0:502";
    private bool _isFloating;

    public SimulatorViewModel()
        : this(1, loadSavedConfig: true, suggestedPort: null, conflictChecker: null)
    {
    }

    public SimulatorViewModel(
        int instanceNumber,
        bool loadSavedConfig,
        int? suggestedPort,
        Func<SimulatorViewModel, SimulatorConfig, string?>? conflictChecker)
    {
        InstanceNumber = instanceNumber;
        OwnerId = Guid.NewGuid();
        _conflictChecker = conflictChecker;
        DisplayName = $"Slave {instanceNumber}";

        var saved = loadSavedConfig ? _configStore.TryLoad() : null;
        if (saved is not null)
        {
            ApplyConfig(saved);
        }

        if (suggestedPort is int port)
        {
            Port = port;
        }

        RebuildTablesFromConfig(saved);
        InitPatternCommands();
        RebuildGraphOptions();
        StartCommand = new AsyncRelayCommand(StartAsync, () => !IsRunning);
        StopCommand = new AsyncRelayCommand(StopAsync, () => IsRunning);
        SaveConfigCommand = new RelayCommand(SaveConfig);
        ReloadTablesCommand = new RelayCommand(() =>
        {
            RebuildTablesFromConfig();
            RefreshRegisterPatternLabels();
            RebuildGraphOptions();
        }, () => CanEditTables);
        ReseedCommand = new RelayCommand(WriteUiToDataStore, () => IsRunning);
        RefreshTitles();
    }

    public int InstanceNumber { get; }

    public Guid OwnerId { get; }

    public bool IsFloating
    {
        get => _isFloating;
        set => SetProperty(ref _isFloating, value);
    }

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (SetProperty(ref _displayName, string.IsNullOrWhiteSpace(value) ? $"Slave {InstanceNumber}" : value.Trim()))
            {
                RefreshTitles();
            }
        }
    }

    public string TabTitle
    {
        get => _tabTitle;
        private set => SetProperty(ref _tabTitle, value);
    }

    public string TabSubtitle
    {
        get => _tabSubtitle;
        private set => SetProperty(ref _tabSubtitle, value);
    }

    public string Title => $"{TabTitle} — {TabSubtitle}";

    public string SelectedTransport
    {
        get => _selectedTransport;
        set
        {
            if (SetProperty(ref _selectedTransport, value))
            {
                OnPropertyChanged(nameof(ShowNetworkFields));
                OnPropertyChanged(nameof(ShowSerialFields));
                RefreshTitles();
            }
        }
    }

    public string ListenAddress
    {
        get => _listenAddress;
        set
        {
            if (SetProperty(ref _listenAddress, value))
            {
                RefreshTitles();
            }
        }
    }

    public int Port
    {
        get => _port;
        set
        {
            if (SetProperty(ref _port, value))
            {
                RefreshTitles();
            }
        }
    }

    public byte UnitId
    {
        get => _unitId;
        set
        {
            if (SetProperty(ref _unitId, value))
            {
                RefreshTitles();
            }
        }
    }

    public int HoldingRegisterCount
    {
        get => _holdingRegisterCount;
        set => SetProperty(ref _holdingRegisterCount, Math.Max(0, value));
    }

    public int InputRegisterCount
    {
        get => _inputRegisterCount;
        set => SetProperty(ref _inputRegisterCount, Math.Max(0, value));
    }

    public int CoilCount
    {
        get => _coilCount;
        set => SetProperty(ref _coilCount, Math.Max(0, value));
    }

    public int DiscreteInputCount
    {
        get => _discreteInputCount;
        set => SetProperty(ref _discreteInputCount, Math.Max(0, value));
    }

    public string SerialPortName
    {
        get => _serialPortName;
        set
        {
            if (SetProperty(ref _serialPortName, value))
            {
                RefreshTitles();
            }
        }
    }

    public int BaudRate
    {
        get => _baudRate;
        set => SetProperty(ref _baudRate, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                CanEditTables = !value;
                ((AsyncRelayCommand)StartCommand).NotifyCanExecuteChanged();
                ((AsyncRelayCommand)StopCommand).NotifyCanExecuteChanged();
                ((RelayCommand)ReloadTablesCommand).NotifyCanExecuteChanged();
                ((RelayCommand)ReseedCommand).NotifyCanExecuteChanged();
                RefreshTitles();
            }
        }
    }

    public bool CanEditTables
    {
        get => _canEditTables;
        private set
        {
            if (SetProperty(ref _canEditTables, value))
            {
                ((RelayCommand)ReloadTablesCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public bool ShowNetworkFields => SelectedTransport is nameof(SimulatorTransport.Tcp) or nameof(SimulatorTransport.Udp);
    public bool ShowSerialFields => SelectedTransport == nameof(SimulatorTransport.SerialRtu);

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string? ErrorText
    {
        get => _errorText;
        private set => SetProperty(ref _errorText, value);
    }

    public string ConfigFilePath => _configStore.FilePath;

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand SaveConfigCommand { get; }
    public ICommand ReloadTablesCommand { get; }
    public ICommand ReseedCommand { get; }

    private async Task StartAsync()
    {
        ErrorText = null;
        try
        {
            var config = BuildConfig();
            var conflict = _conflictChecker?.Invoke(this, config);
            if (!string.IsNullOrWhiteSpace(conflict))
            {
                ErrorText = conflict;
                StatusText = "Start failed — endpoint in use by another slave tab";
                return;
            }

            ReleaseSerialLease();
            if (config.Transport == SimulatorTransport.SerialRtu)
            {
                _serialLease = SerialPortGate.Acquire(config.SerialPortName ?? "COM1", OwnerId);
            }

            config.InitialHoldingRegisters = HoldingRegisters.Select(r => r.Value).ToArray();
            config.InitialInputRegisters = InputRegisters.Select(r => r.Value).ToArray();
            config.InitialCoils = Coils.Select(c => c.Value).ToArray();
            config.InitialDiscreteInputs = DiscreteInputs.Select(c => c.Value).ToArray();

            await _host.StartAsync(config).ConfigureAwait(true);
            IsRunning = true;
            _boundPort = _host.BoundPort;
            var bound = _boundPort;
            StatusText = bound is int p && ShowNetworkFields
                ? $"Listening — {_host.StatusMessage} (bound port {p})"
                : $"Listening — {_host.StatusMessage}";
            LoadTablesFromDataStore(_host.DataStore);
            _holdingEngine.Reset();
            _inputEngine.Reset();
            StartBackgroundRefresh();
            RefreshTitles();
        }
        catch (Exception ex)
        {
            ReleaseSerialLease();
            ErrorText = ex.Message;
            StatusText = "Start failed";
            IsRunning = false;
            _boundPort = null;
        }
    }

    private async Task StopAsync()
    {
        await StopBackgroundRefreshAsync().ConfigureAwait(true);
        await _host.StopAsync().ConfigureAwait(true);
        ReleaseSerialLease();
        _boundPort = null;
        IsRunning = false;
        StatusText = "Stopped";
        RefreshTitles();
    }

    /// <summary>Listen settings as they would be started, using the bound port while running.</summary>
    public SimulatorConfig GetEndpointSnapshot()
    {
        var config = BuildConfig();
        if (IsRunning && _boundPort is int bound && config.Transport != SimulatorTransport.SerialRtu)
        {
            config.Port = bound;
        }

        return config;
    }

    private void SaveConfig()
    {
        var config = BuildConfig();
        config.InitialHoldingRegisters = HoldingRegisters.Select(r => r.Value).ToArray();
        config.InitialInputRegisters = InputRegisters.Select(r => r.Value).ToArray();
        config.InitialCoils = Coils.Select(c => c.Value).ToArray();
        config.InitialDiscreteInputs = DiscreteInputs.Select(c => c.Value).ToArray();
        _configStore.Save(config);
        StatusText = IsRunning ? StatusText : $"Saved configuration to {_configStore.FilePath}";
    }

    private SimulatorConfig BuildConfig()
    {
        var config = new SimulatorConfig
        {
            Transport = Enum.Parse<SimulatorTransport>(SelectedTransport),
            ListenAddress = ListenAddress.Trim(),
            Port = Port,
            UnitId = UnitId,
            HoldingRegisterCount = HoldingRegisterCount,
            InputRegisterCount = InputRegisterCount,
            CoilCount = CoilCount,
            DiscreteInputCount = DiscreteInputCount,
            SerialPortName = SerialPortName,
            BaudRate = BaudRate
        };
        ApplyPatternSettingsToConfig(config);
        return config;
    }

    private void ApplyConfig(SimulatorConfig config)
    {
        SelectedTransport = config.Transport.ToString();
        ListenAddress = config.ListenAddress;
        Port = config.Port;
        UnitId = config.UnitId;
        HoldingRegisterCount = config.HoldingRegisterCount;
        InputRegisterCount = config.InputRegisterCount;
        CoilCount = config.CoilCount;
        DiscreteInputCount = config.DiscreteInputCount;
        SerialPortName = config.SerialPortName ?? "COM1";
        BaudRate = config.BaudRate;
        LoadPatternSettingsFromConfig(config);
    }

    private void RebuildTablesFromConfig(SimulatorConfig? seed = null)
    {
        ReplaceRegisterRows(HoldingRegisters, HoldingRegisterCount, seed?.InitialHoldingRegisters);
        ReplaceRegisterRows(InputRegisters, InputRegisterCount, seed?.InitialInputRegisters);
        ReplaceCoilRows(Coils, CoilCount, seed?.InitialCoils);
        ReplaceCoilRows(DiscreteInputs, DiscreteInputCount, seed?.InitialDiscreteInputs);
    }

    private static void ReplaceRegisterRows(ObservableCollection<RegisterPointRowViewModel> target, int count, ushort[]? configSeed)
    {
        target.Clear();
        for (var i = 0; i < count; i++)
        {
            ushort value = 0;
            if (configSeed is not null && i < configSeed.Length)
            {
                value = configSeed[i];
            }

            target.Add(new RegisterPointRowViewModel { Address = i, Value = value });
        }
    }

    private static void ReplaceCoilRows(ObservableCollection<CoilPointRowViewModel> target, int count, bool[]? configSeed)
    {
        target.Clear();
        for (var i = 0; i < count; i++)
        {
            var value = configSeed is not null && i < configSeed.Length && configSeed[i];
            target.Add(new CoilPointRowViewModel { Address = i, Value = value });
        }
    }

    private void LoadTablesFromDataStore(SlaveDataStore store)
    {
        if (HoldingRegisterCount > 0)
        {
            var values = store.HoldingRegisters.ReadPoints(0, (ushort)HoldingRegisterCount);
            for (var i = 0; i < values.Length && i < HoldingRegisters.Count; i++)
            {
                HoldingRegisters[i].Value = values[i];
            }
        }

        if (InputRegisterCount > 0)
        {
            var values = store.InputRegisters.ReadPoints(0, (ushort)InputRegisterCount);
            for (var i = 0; i < values.Length && i < InputRegisters.Count; i++)
            {
                InputRegisters[i].Value = values[i];
            }
        }

        if (CoilCount > 0)
        {
            var values = store.CoilDiscretes.ReadPoints(0, (ushort)CoilCount);
            for (var i = 0; i < values.Length && i < Coils.Count; i++)
            {
                Coils[i].Value = values[i];
            }
        }

        if (DiscreteInputCount > 0)
        {
            var values = store.CoilInputs.ReadPoints(0, (ushort)DiscreteInputCount);
            for (var i = 0; i < values.Length && i < DiscreteInputs.Count; i++)
            {
                DiscreteInputs[i].Value = values[i];
            }
        }
    }

    private void WriteUiToDataStore()
    {
        if (!IsRunning)
        {
            return;
        }

        var store = _host.DataStore;
        if (HoldingRegisters.Count > 0)
        {
            store.HoldingRegisters.WritePoints(0, HoldingRegisters.Select(r => r.Value).ToArray());
        }

        if (InputRegisters.Count > 0)
        {
            store.InputRegisters.WritePoints(0, InputRegisters.Select(r => r.Value).ToArray());
        }

        if (Coils.Count > 0)
        {
            store.CoilDiscretes.WritePoints(0, Coils.Select(c => c.Value).ToArray());
        }

        if (DiscreteInputs.Count > 0)
        {
            store.CoilInputs.WritePoints(0, DiscreteInputs.Select(c => c.Value).ToArray());
        }

        StatusText = $"Pushed table values to slave datastore — {_host.StatusMessage}";
    }

    private void StartBackgroundRefresh()
    {
        _refreshCts = new CancellationTokenSource();
        var token = _refreshCts.Token;
        _refreshTask = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(Math.Max(20, PatternTickMs), token).ConfigureAwait(false);
                    if (!IsRunning)
                    {
                        continue;
                    }

                    // Tick on the UI thread from the VM so background (non-selected)
                    // slave tabs keep animating even when their view is not mounted.
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        if (IsRunning)
                        {
                            OnPatternTick();
                        }
                    });
                    DataStoreRefreshed?.Invoke(this, _host.DataStore);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }, token);
    }

    public event EventHandler<SlaveDataStore>? DataStoreRefreshed;

    /// <summary>Advances patterns + graph on the UI thread.</summary>
    public void OnPatternTick() => TickPatterns();

    private async Task StopBackgroundRefreshAsync()
    {
        if (_refreshCts is null)
        {
            return;
        }

        await _refreshCts.CancelAsync().ConfigureAwait(false);
        if (_refreshTask is not null)
        {
            try
            {
                await _refreshTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // expected
            }
        }

        _refreshCts.Dispose();
        _refreshCts = null;
        _refreshTask = null;
    }

    public void OnRegisterEdited(RegisterPointRowViewModel row, bool holding)
    {
        if (!IsRunning)
        {
            return;
        }

        var store = _host.DataStore;
        if (holding)
        {
            store.HoldingRegisters.WritePoints((ushort)row.Address, [row.Value]);
        }
        else
        {
            store.InputRegisters.WritePoints((ushort)row.Address, [row.Value]);
        }
    }

    public void OnCoilEdited(CoilPointRowViewModel row, bool coil)
    {
        if (!IsRunning)
        {
            return;
        }

        var store = _host.DataStore;
        if (coil)
        {
            store.CoilDiscretes.WritePoints((ushort)row.Address, [row.Value]);
        }
        else
        {
            store.CoilInputs.WritePoints((ushort)row.Address, [row.Value]);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopBackgroundRefreshAsync().ConfigureAwait(false);
        ReleaseSerialLease();
        await _host.DisposeAsync().ConfigureAwait(false);
    }

    private void ReleaseSerialLease()
    {
        _serialLease?.Dispose();
        _serialLease = null;
    }

    private void RefreshTitles()
    {
        TabTitle = DisplayName;
        TabSubtitle = ShowSerialFields
            ? $"RTU {SerialPortName} · ID {UnitId}"
            : $"{SelectedTransport.ToUpperInvariant()} {ListenAddress}:{(_boundPort ?? Port)} · ID {UnitId}";
        OnPropertyChanged(nameof(Title));
    }
}