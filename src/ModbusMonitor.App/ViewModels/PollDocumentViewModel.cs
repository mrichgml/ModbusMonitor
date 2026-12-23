using System.Collections.ObjectModel;
using System.IO.Ports;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Core.Workspace;

namespace ModbusMonitor.App.ViewModels;

public partial class PollDocumentViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly PollEngine _engine;
    private readonly int _documentNumber;
    private bool _syncingFromModel;
    private Avalonia.Threading.DispatcherTimer? _statsTimer;

    public PollDocumentViewModel(IModbusSessionFactory sessionFactory, int documentNumber)
    {
        _documentNumber = documentNumber;
        _engine = new PollEngine(sessionFactory);
        Connection = new ConnectionSettings
        {
            DisplayName = $"Poll {_documentNumber}",
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = 502
        };
        Definition = new PollDefinition();
        DocumentName = $"Poll {_documentNumber}";
        _engine.Configure(Connection, Definition);
        _engine.StateChanged += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(RefreshStatus);
        _engine.CellsUpdated += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(RefreshCells);
        _engine.WatchHit += OnWatchHit;
        RefreshSerialPorts();
        SyncUiFromModels();
        RebuildCellVms();
        RefreshStatus();
        UpdateTitle();
    }

    public ObservableCollection<RegisterCellViewModel> Cells { get; } = [];

    public ObservableCollection<RegisterRowViewModel> RegisterRows { get; } = [];

    /// <summary>One placeholder per column group — used to render the header strip.</summary>
    public ObservableCollection<int> ColumnHeaders { get; } = [];

    public ObservableCollection<string> SerialPorts { get; } = [];

    public Array ConnectionTypes { get; } = Enum.GetValues(typeof(ConnectionType));

    public IReadOnlyList<ModbusFunction> ReadFunctions { get; } =
    [
        ModbusFunction.ReadCoils,
        ModbusFunction.ReadDiscreteInputs,
        ModbusFunction.ReadHoldingRegisters,
        ModbusFunction.ReadInputRegisters
    ];

    public int[] BaudRates { get; } = [1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];

    public int[] DataBitsOptions { get; } = [5, 6, 7, 8];

    public Array Parities { get; } = Enum.GetValues(typeof(Parity));

    public Array StopBitsValues { get; } = Enum.GetValues(typeof(StopBits));

    public Array Handshakes { get; } = Enum.GetValues(typeof(Handshake));

    [ObservableProperty] private string _title = "Poll";
    [ObservableProperty] private string _tabTitle = "Poll 1";
    /// <summary>User-visible name shown on the document tab.</summary>
    [ObservableProperty] private string _documentName = "Poll 1";
    [ObservableProperty] private string _statusText = "Disconnected";
    [ObservableProperty] private string _statsText = "Tx 0  Err 0";
    [ObservableProperty] private string _connectionSummary = "TCP 127.0.0.1:502";
    [ObservableProperty] private string _tabSubtitle = "TCP 127.0.0.1:502";
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isPolling;
    [ObservableProperty] private bool _isFloating;
    [ObservableProperty] private string? _lastError;
    [ObservableProperty] private RegisterCellViewModel? _selectedCell;

    // Connection fields shown inline
    [ObservableProperty] private ConnectionType _connectionType = ConnectionType.TcpIp;
    [ObservableProperty] private string _host = "127.0.0.1";
    [ObservableProperty] private decimal _port = 502;
    [ObservableProperty] private string _portName = "COM1";
    [ObservableProperty] private int _baudRate = 9600;
    [ObservableProperty] private int _dataBits = 8;
    [ObservableProperty] private Parity _parity = Parity.None;
    [ObservableProperty] private StopBits _stopBits = StopBits.One;
    [ObservableProperty] private Handshake _handshake = Handshake.None;
    [ObservableProperty] private bool _rtsEnable;
    [ObservableProperty] private bool _dtrEnable;
    [ObservableProperty] private decimal _responseTimeoutMs = 1000;

    // Poll definition fields shown inline
    [ObservableProperty] private decimal _slaveId = 1;
    [ObservableProperty] private ModbusFunction _function = ModbusFunction.ReadHoldingRegisters;
    [ObservableProperty] private decimal _address;
    [ObservableProperty] private decimal _quantity = 10;
    [ObservableProperty] private decimal _scanRateMs = 500;
    [ObservableProperty] private bool _pollingEnabled = true;
    [ObservableProperty] private decimal _displayColumns = 3;

    public int DocumentNumber => _documentNumber;

    public ConnectionSettings Connection { get; private set; }

    public PollDefinition Definition { get; private set; }

    public bool IsSerial =>
        ConnectionType is ConnectionType.SerialRtu or ConnectionType.SerialAscii;

    public bool IsEthernet => !IsSerial;

    public bool CanEditConnection => !IsConnected;

    /// <summary>Connected Modbus session for tools (address/slave scan); null when disconnected.</summary>
    public ModbusMonitor.Core.Transport.IModbusSession? ActiveSession => _engine.ActiveSession;

    /// <summary>Ask the host window to open the advanced connection dialog.</summary>
    public event EventHandler? AdvancedConnectionRequested;

    /// <summary>Ask the host window to open the full poll-definition dialog.</summary>
    public event EventHandler? AdvancedDefinitionRequested;

    /// <summary>Raised after register cells refresh from a successful poll cycle.</summary>
    public event EventHandler? SamplesUpdated;

    /// <summary>Raised on the UI thread when a watched value is read.</summary>
    public event EventHandler<RegisterWatchHit>? WatchMatched;

    private string? _watchPauseNote;

    partial void OnConnectionTypeChanged(ConnectionType value)
    {
        OnPropertyChanged(nameof(IsSerial));
        OnPropertyChanged(nameof(IsEthernet));
        if (!_syncingFromModel)
        {
            Port = value switch
            {
                ConnectionType.TcpIpSecure => 802,
                ConnectionType.TcpIp or ConnectionType.UdpIp
                    or ConnectionType.RtuOverTcp or ConnectionType.AsciiOverTcp
                    or ConnectionType.RtuOverUdp or ConnectionType.AsciiOverUdp => 502,
                _ => Port
            };
        }

        PushConnectionFromUi();
    }

    partial void OnHostChanged(string value) => PushConnectionFromUi();
    partial void OnPortChanged(decimal value) => PushConnectionFromUi();
    partial void OnPortNameChanged(string value) => PushConnectionFromUi();
    partial void OnBaudRateChanged(int value) => PushConnectionFromUi();
    partial void OnDataBitsChanged(int value) => PushConnectionFromUi();
    partial void OnParityChanged(Parity value) => PushConnectionFromUi();
    partial void OnStopBitsChanged(StopBits value) => PushConnectionFromUi();
    partial void OnHandshakeChanged(Handshake value) => PushConnectionFromUi();
    partial void OnRtsEnableChanged(bool value) => PushConnectionFromUi();
    partial void OnDtrEnableChanged(bool value) => PushConnectionFromUi();
    partial void OnResponseTimeoutMsChanged(decimal value) => PushConnectionFromUi();

    partial void OnSlaveIdChanged(decimal value) => PushDefinitionFromUi();
    partial void OnFunctionChanged(ModbusFunction value) => PushDefinitionFromUi();
    partial void OnAddressChanged(decimal value) => PushDefinitionFromUi();
    partial void OnQuantityChanged(decimal value) => PushDefinitionFromUi();
    partial void OnScanRateMsChanged(decimal value) => PushDefinitionFromUi();
    partial void OnPollingEnabledChanged(bool value) => PushDefinitionFromUi();
    partial void OnDisplayColumnsChanged(decimal value) => PushDefinitionFromUi();
    partial void OnSelectedCellChanged(RegisterCellViewModel? value)
    {
        foreach (var cell in Cells)
        {
            cell.IsSelected = ReferenceEquals(cell, value);
        }
    }

    [RelayCommand]
    private void SelectCell(RegisterCellViewModel? cell) => SelectedCell = cell;

    public void ApplyConnection(ConnectionSettings settings)
    {
        Connection = settings.Clone();
        if (string.IsNullOrWhiteSpace(Connection.DisplayName))
        {
            Connection.DisplayName = string.IsNullOrWhiteSpace(DocumentName)
                ? $"Poll {_documentNumber}"
                : DocumentName.Trim();
        }
        else
        {
            DocumentName = Connection.DisplayName;
        }

        _engine.Configure(Connection, Definition);
        SyncUiFromModels();
        UpdateTitle();
        RefreshStatus();
    }

    partial void OnDocumentNameChanged(string value)
    {
        if (_syncingFromModel)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(value) ? $"Poll {_documentNumber}" : value.Trim();
        Connection.DisplayName = name;
        UpdateTitle();
    }

    public void ApplyDefinition(PollDefinition definition)
    {
        Definition = definition.Clone();
        _engine.Configure(Connection, Definition);
        SyncUiFromModels();
        RebuildCellVms();
        UpdateTitle();
        RefreshStatus();
    }

    public WorkspaceDocument ToWorkspaceDocument()
    {
        CommitUiToModels();
        return new WorkspaceDocument
        {
            Title = DocumentName,
            Connection = Connection.Clone(),
            Definition = Definition.Clone(),
            CellNames = Cells.Select(c => c.Name).ToList(),
            CellFormats = Cells.Select(c => c.Format).ToList(),
            CellScales = Cells.Select(c => c.Cell.Scale).ToList(),
            CellOffsets = Cells.Select(c => c.Cell.Offset).ToList(),
            CellBackgrounds = Cells.Select(c => c.BackgroundHex).ToList(),
            CellWatches = Cells.Select(c => c.Cell.WatchValue).ToList(),
            IsFloating = IsFloating
        };
    }

    public void LoadFromWorkspace(WorkspaceDocument document)
    {
        Connection = document.Connection.Clone();
        Definition = document.Definition.Clone();
        var name = !string.IsNullOrWhiteSpace(document.Title)
            ? document.Title
            : !string.IsNullOrWhiteSpace(Connection.DisplayName)
                ? Connection.DisplayName
                : $"Poll {_documentNumber}";
        DocumentName = name;
        Connection.DisplayName = name;
        IsFloating = document.IsFloating;
        _engine.Configure(Connection, Definition);
        SyncUiFromModels();
        RebuildCellVms();
        for (var i = 0; i < Cells.Count && i < document.CellNames.Count; i++)
        {
            Cells[i].Name = document.CellNames[i];
            Cells[i].Cell.Name = document.CellNames[i];
        }

        for (var i = 0; i < Cells.Count && i < document.CellFormats.Count; i++)
        {
            Cells[i].Format = document.CellFormats[i];
            Cells[i].Cell.Format = document.CellFormats[i];
        }

        for (var i = 0; i < Cells.Count && i < document.CellScales.Count; i++)
        {
            Cells[i].Cell.Scale = document.CellScales[i];
            Cells[i].Scale = document.CellScales[i];
        }

        for (var i = 0; i < Cells.Count && i < document.CellOffsets.Count; i++)
        {
            Cells[i].Cell.Offset = document.CellOffsets[i];
            Cells[i].Offset = document.CellOffsets[i];
        }

        for (var i = 0; i < Cells.Count && i < document.CellBackgrounds.Count; i++)
        {
            Cells[i].BackgroundHex = document.CellBackgrounds[i] ?? string.Empty;
        }

        var watches = document.CellWatches ?? [];
        for (var i = 0; i < Cells.Count && i < watches.Count; i++)
        {
            Cells[i].Cell.WatchValue = watches[i]?.Trim() ?? string.Empty;
        }

        foreach (var cell in Cells)
        {
            cell.SyncFromModel();
        }

        RefreshStatus();
        UpdateTitle();
    }

    public void RefreshSelectedCell() => SelectedCell?.SyncFromModel();

    [RelayCommand]
    private void RefreshSerialPorts()
    {
        var selected = PortName;
        SerialPorts.Clear();
        foreach (var name in SerialPort.GetPortNames().OrderBy(n => n))
        {
            SerialPorts.Add(name);
        }

        if (SerialPorts.Count == 0)
        {
            return;
        }

        if (!SerialPorts.Contains(selected))
        {
            PortName = SerialPorts[0];
        }
    }

    [RelayCommand]
    private void OpenAdvancedConnection() => AdvancedConnectionRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void OpenAdvancedDefinition() => AdvancedDefinitionRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task ConnectAsync()
    {
        CommitUiToModels();
        ApplyEngineConfiguration();
        try
        {
            await _engine.ConnectAsync();
            if (Definition.PollingEnabled)
            {
                _watchPauseNote = null;
                _engine.StartPolling();
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }

        RefreshStatus();
        OnPropertyChanged(nameof(CanEditConnection));
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        await _engine.DisconnectAsync();
        RefreshStatus();
        OnPropertyChanged(nameof(CanEditConnection));
    }

    [RelayCommand]
    private void StartPolling()
    {
        CommitUiToModels();
        ApplyEngineConfiguration();
        _watchPauseNote = null;
        _engine.StartPolling();
        RefreshStatus();
    }

    [RelayCommand]
    private async Task StopPollingAsync()
    {
        await _engine.StopPollingAsync();
        RefreshStatus();
    }

    [RelayCommand]
    private async Task PollOnceAsync()
    {
        CommitUiToModels();
        ApplyEngineConfiguration();
        try
        {
            await _engine.PollOnceAsync();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }

        RefreshStatus();
    }

    public async Task WriteValueAsync(string text)
    {
        var cell = GroupHead(SelectedCell);
        if (cell is null)
        {
            throw new InvalidOperationException("Select a cell first.");
        }

        if (!RegisterFormatter.TryParseWriteValue(text, cell.Format, out var registers))
        {
            throw new FormatException("Could not parse value for the selected display format.");
        }

        await _engine.WriteAsync(cell.Address, registers, Definition.IsCoilOrDiscrete);
        await _engine.PollOnceAsync();
    }

    /// <summary>Head cell of the multi-word group that owns <paramref name="cell"/>.</summary>
    public RegisterCellViewModel? GroupHead(RegisterCellViewModel? cell)
    {
        if (cell is null || Cells.Count == 0)
        {
            return cell;
        }

        var formats = Cells.Select(c => c.Cell.Format).ToList();
        var head = RegisterGroupLayout.HeadIndex(formats, cell.Cell.Index, Definition.RegisterStride);
        return head >= 0 && head < Cells.Count ? Cells[head] : cell;
    }

    private IEnumerable<RegisterCellViewModel> SelectedHeads()
    {
        var targets = Cells.Where(c => c.IsSelected).ToList();
        if (targets.Count == 0 && SelectedCell is not null)
        {
            targets.Add(SelectedCell);
        }

        var seen = new HashSet<int>();
        foreach (var cell in targets)
        {
            var head = GroupHead(cell);
            if (head is null || !seen.Add(head.Cell.Index))
            {
                continue;
            }

            yield return head;
        }
    }

    private void OnWatchHit(object? sender, RegisterWatchHit hit)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (hit.StoppedPolling)
            {
                _watchPauseNote = WatchPauseNote(hit);
                RefreshStatus();
            }

            WatchMatched?.Invoke(this, hit);
        });
    }

    private static string WatchPauseNote(RegisterWatchHit hit)
    {
        if (hit.Matches.Count == 1)
        {
            var match = hit.Matches[0];
            var who = string.IsNullOrWhiteSpace(match.Name) ? $"address {match.Address}" : match.Name;
            return $"Watch: {who} is {match.DisplayValue}. Polling paused.";
        }

        return $"Watch: {hit.Matches.Count} registers matched. Polling paused.";
    }

    /// <summary>
    /// Excel-style fill: copy name, format, or write the source value onto target cells.
    /// </summary>
    public async Task FillCellsAsync(
        RegisterCellViewModel source,
        IReadOnlyList<int> targetIndexes,
        RegisterGridFillField field)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(targetIndexes);

        var targets = targetIndexes
            .Where(i => i >= 0 && i < Cells.Count)
            .Select(i => Cells[i])
            .Where(c => !ReferenceEquals(c, source))
            .ToList();

        if (targets.Count == 0)
        {
            return;
        }

        if (field is RegisterGridFillField.Format or RegisterGridFillField.Value)
        {
            source = GroupHead(source) ?? source;
        }

        switch (field)
        {
            case RegisterGridFillField.Name:
                foreach (var target in targets)
                {
                    target.Name = source.Name;
                }

                return;

            case RegisterGridFillField.Format:
                foreach (var target in targets)
                {
                    target.Cell.Format = source.Format;
                    target.Format = source.Format;
                }

                RepaintRegisterGroups();
                return;

            case RegisterGridFillField.Value:
                if (!_engine.IsConnected)
                {
                    LastError = "Connect before filling values onto other registers.";
                    return;
                }

                if (!TryGetWriteRegisters(source, out var registers))
                {
                    LastError = "Could not parse the source value to copy.";
                    return;
                }

                LastError = null;
                var span = RegisterGroupLayout.CellCountFor(source.Format, Definition.RegisterStride);
                var writtenHeads = new List<int>();
                foreach (var target in targets.OrderBy(t => t.Cell.Index))
                {
                    if (writtenHeads.Any(head => target.Cell.Index >= head && target.Cell.Index < head + span))
                    {
                        continue;
                    }

                    await _engine.WriteAsync(target.Address, registers, Definition.IsCoilOrDiscrete);
                    writtenHeads.Add(target.Cell.Index);
                }

                await _engine.PollOnceAsync();
                return;
        }
    }

    private static bool TryGetWriteRegisters(RegisterCellViewModel source, out ushort[] registers)
    {
        var formatted = source.Cell.FormattedValue;
        if (!string.IsNullOrWhiteSpace(formatted) &&
            formatted is not ("-" or "—") &&
            RegisterFormatter.TryParseWriteValue(formatted, source.Format, out registers))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(source.DisplayValue) &&
            RegisterFormatter.TryParseWriteValue(source.DisplayValue, source.Format, out registers))
        {
            return true;
        }

        return RegisterFormatter.TryParseWriteValue(
            source.Cell.RawValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            DisplayFormat.Unsigned16,
            out registers);
    }

    public void SetWatchValue(string? value)
    {
        var watch = value?.Trim() ?? string.Empty;
        if (watch is "—" or "-")
        {
            watch = string.Empty;
        }

        foreach (var head in SelectedHeads())
        {
            head.Cell.WatchValue = watch;
        }
    }

    public string CurrentWatchText()
    {
        var cell = GroupHead(SelectedCell) ?? SelectedCell;
        if (cell is null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(cell.Cell.WatchValue))
        {
            return cell.Cell.WatchValue;
        }

        var shown = cell.DisplayValue;
        return shown is null or "" or "—" or "-" ? string.Empty : shown;
    }

    public void SetCellFormat(DisplayFormat format)
    {
        var targets = SelectedHeads().ToList();
        if (targets.Count == 0)
        {
            return;
        }

        var formats = Cells.Select(c => c.Cell.Format).ToList();
        var heads = new HashSet<int>();
        foreach (var cell in targets)
        {
            heads.Add(RegisterGroupLayout.HeadIndex(formats, cell.Cell.Index, Definition.RegisterStride));
        }

        foreach (var head in heads)
        {
            if (head < 0 || head >= Cells.Count)
            {
                continue;
            }

            Cells[head].Cell.Format = format;
            Cells[head].Format = format;
        }

        if (Definition.IsCoilOrDiscrete)
        {
            foreach (var head in heads)
            {
                if (head < 0 || head >= Cells.Count)
                {
                    continue;
                }

                var model = Cells[head].Cell;
                var formatted = RegisterFormatter.Format([], 0, model.Format, bitValue: model.BoolValue, scale: model.Scale, offset: model.Offset);
                model.FormattedValue = formatted;
                model.DisplayValue = Core.Display.DisplayStyleResolver.ResolveLabel(model.RawValue, formatted, Definition.ValueNames);
                model.ForegroundHex = Core.Display.DisplayStyleResolver.ResolveForeground(model.RawValue, Definition.ColorRules);
                Cells[head].SyncFromModel();
            }

            return;
        }

        RepaintRegisterGroups();
    }

    private void RepaintRegisterGroups()
    {
        _engine.RepaintRegisterDisplay();
        RefreshCells();
    }

    public void SetCellBackgrounds(IEnumerable<RegisterCellViewModel> cells, string? hex)
    {
        var color = hex?.Trim() ?? string.Empty;
        foreach (var cell in cells)
        {
            cell.BackgroundHex = color;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _statsTimer?.Stop();
        await _engine.DisposeAsync();
    }

    private void EnsureStatsTimer()
    {
        if (_engine.IsConnected)
        {
            if (_statsTimer is null)
            {
                _statsTimer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _statsTimer.Tick += (_, _) => UpdateStatsText();
            }

            if (!_statsTimer.IsEnabled)
            {
                _statsTimer.Start();
            }

            return;
        }

        _statsTimer?.Stop();
    }

    private void UpdateStatsText()
    {
        StatsText =
            $"Conn {PollEngine.FormatElapsed(_engine.ConnectionTime)}  " +
            $"Run {PollEngine.FormatElapsed(_engine.RunTime)}  " +
            $"Tx {_engine.TxCount}  Err {_engine.ErrorCount}  {_engine.LastDuration.TotalMilliseconds:0} ms";
    }

    private void PushConnectionFromUi()
    {
        if (_syncingFromModel)
        {
            return;
        }

        CommitUiToModels();
        ApplyEngineConfiguration();
        UpdateTitle();
        ConnectionSummary = Connection.Summarize();
    }

    private void PushDefinitionFromUi()
    {
        if (_syncingFromModel)
        {
            return;
        }

        var previousColumns = Definition.DisplayColumns;
        CommitUiToModels();
        var rebuilt = ApplyEngineConfiguration();
        if (!rebuilt && Definition.DisplayColumns != previousColumns)
        {
            RebuildRegisterRows();
        }

        UpdateTitle();
    }

    /// <summary>
    /// Pushes models into the engine and rebinds grid VMs whenever cell instances were replaced.
    /// </summary>
    private bool ApplyEngineConfiguration()
    {
        var rebuilt = _engine.Configure(Connection, Definition);
        if (rebuilt || CellsNeedRebind())
        {
            RebuildCellVms();
            return true;
        }

        return false;
    }

    private bool CellsNeedRebind()
    {
        if (Cells.Count != _engine.Cells.Count)
        {
            return true;
        }

        for (var i = 0; i < Cells.Count; i++)
        {
            if (!ReferenceEquals(Cells[i].Cell, _engine.Cells[i]))
            {
                return true;
            }
        }

        return false;
    }

    private void CommitUiToModels()
    {
        Connection.ConnectionType = ConnectionType;
        Connection.Host = Host.Trim();
        Connection.Port = (int)Port;
        Connection.PortName = PortName;
        Connection.BaudRate = BaudRate;
        Connection.DataBits = DataBits;
        Connection.Parity = Parity;
        Connection.StopBits = StopBits;
        Connection.Handshake = Handshake;
        Connection.RtsEnable = RtsEnable;
        Connection.DtrEnable = DtrEnable;
        Connection.ResponseTimeoutMs = (int)ResponseTimeoutMs;
        Connection.DisplayName = string.IsNullOrWhiteSpace(DocumentName)
            ? $"Poll {_documentNumber}"
            : DocumentName.Trim();

        Definition.SlaveId = (byte)SlaveId;
        Definition.Function = Function;
        Definition.Address = (ushort)Address;
        Definition.Quantity = (ushort)Math.Clamp((int)Quantity, 1, 2000);
        Definition.ScanRateMs = (int)ScanRateMs;
        Definition.PollingEnabled = PollingEnabled;
        Definition.DisplayColumns = RegisterGridLayout.ClampColumns((int)DisplayColumns);
    }

    private void SyncUiFromModels()
    {
        _syncingFromModel = true;
        try
        {
            ConnectionType = Connection.ConnectionType;
            Host = Connection.Host;
            Port = Connection.Port;
            PortName = Connection.PortName;
            BaudRate = Connection.BaudRate;
            DataBits = Connection.DataBits;
            Parity = Connection.Parity;
            StopBits = Connection.StopBits;
            Handshake = Connection.Handshake;
            RtsEnable = Connection.RtsEnable;
            DtrEnable = Connection.DtrEnable;
            ResponseTimeoutMs = Connection.ResponseTimeoutMs;
            if (!string.IsNullOrWhiteSpace(Connection.DisplayName))
            {
                DocumentName = Connection.DisplayName;
            }

            SlaveId = Definition.SlaveId;
            Function = Definition.Function;
            Address = Definition.Address;
            Quantity = Definition.Quantity;
            ScanRateMs = Definition.ScanRateMs;
            PollingEnabled = Definition.PollingEnabled;
            DisplayColumns = RegisterGridLayout.ClampColumns(Definition.DisplayColumns);

            ConnectionSummary = Connection.Summarize();
            OnPropertyChanged(nameof(IsSerial));
            OnPropertyChanged(nameof(IsEthernet));
            OnPropertyChanged(nameof(CanEditConnection));
        }
        finally
        {
            _syncingFromModel = false;
        }
    }

    private void RebuildCellVms()
    {
        Cells.Clear();
        foreach (var cell in _engine.Cells)
        {
            Cells.Add(new RegisterCellViewModel(cell));
        }

        RebuildRegisterRows();
    }

    private void RebuildRegisterRows()
    {
        var columns = RegisterGridLayout.ClampColumns(Definition.DisplayColumns);
        var quantity = Cells.Count;
        var rows = RegisterGridLayout.RowCount(quantity, columns);

        ColumnHeaders.Clear();
        for (var column = 0; column < columns; column++)
        {
            ColumnHeaders.Add(column);
        }

        RegisterRows.Clear();
        for (var row = 0; row < rows; row++)
        {
            var slots = new RegisterSlotViewModel[columns];
            for (var column = 0; column < columns; column++)
            {
                var index = RegisterGridLayout.CellIndex(row, column, quantity, columns);
                slots[column] = new RegisterSlotViewModel(index >= 0 ? Cells[index] : null);
            }

            RegisterRows.Add(new RegisterRowViewModel(slots));
        }
    }

    private void RefreshCells()
    {
        foreach (var vm in Cells)
        {
            vm.SyncFromModel();
        }

        SamplesUpdated?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<DataLogSample> CaptureSamples()
    {
        var stamp = DateTimeOffset.Now;
        return Cells
            .Where(c => !string.IsNullOrWhiteSpace(c.DisplayValue) && c.DisplayValue is not ("-" or "—"))
            .Select(c =>
            {
                var formatted = c.Cell.FormattedValue;
                double? numeric = null;
                if (!string.IsNullOrWhiteSpace(formatted) &&
                    formatted is not ("-" or "—") &&
                    double.TryParse(formatted, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    numeric = parsed;
                }

                return new DataLogSample
                {
                    Timestamp = stamp,
                    Document = DocumentName,
                    Connection = ConnectionSummary,
                    SlaveId = Definition.SlaveId,
                    Address = c.Address,
                    Name = c.Name,
                    DisplayValue = c.DisplayValue,
                    FormattedValue = formatted,
                    NumericValue = numeric,
                    Format = c.FormatAbbrev
                };
            })
            .ToList();
    }

    private void RefreshStatus()
    {
        IsConnected = _engine.IsConnected;
        IsPolling = _engine.IsPolling;
        LastError = _engine.LastError;
        StatusText = !_engine.IsConnected
            ? "Disconnected"
            : _engine.IsPolling
                ? "Polling"
                : _watchPauseNote ?? "Connected (idle)";
        UpdateStatsText();
        EnsureStatsTimer();
        ConnectionSummary = Connection.Summarize();
        OnPropertyChanged(nameof(CanEditConnection));
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        var name = string.IsNullOrWhiteSpace(DocumentName) ? $"Poll {_documentNumber}" : DocumentName.Trim();
        var summary = Connection.Summarize();
        TabSubtitle = $"{summary} · ID {Definition.SlaveId}";
        TabTitle = name;
        Title = $"{name} — {summary} | ID {Definition.SlaveId} | FC{(byte)Definition.Function:X2} @{Definition.Address}";
    }
}
