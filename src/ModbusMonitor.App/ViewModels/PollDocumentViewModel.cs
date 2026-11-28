using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Core.Workspace;

namespace ModbusMonitor.App.ViewModels;

public partial class PollDocumentViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly PollEngine _engine;
    private int _documentNumber;

    public PollDocumentViewModel(IModbusSessionFactory sessionFactory, int documentNumber)
    {
        _documentNumber = documentNumber;
        _engine = new PollEngine(sessionFactory);
        Connection = new ConnectionSettings
        {
            DisplayName = $"Conn {_documentNumber}",
            ConnectionType = ConnectionType.TcpIp,
            Host = "127.0.0.1",
            Port = 502
        };
        Definition = new PollDefinition();
        _engine.Configure(Connection, Definition);
        _engine.StateChanged += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(RefreshStatus);
        _engine.CellsUpdated += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(RefreshCells);
        RebuildCellVms();
        RefreshStatus();
        UpdateTitle();
    }

    public ObservableCollection<RegisterCellViewModel> Cells { get; } = [];

    [ObservableProperty] private string _title = "Poll";

    [ObservableProperty] private string _tabTitle = "Poll 1";

    [ObservableProperty] private string _statusText = "Disconnected";

    [ObservableProperty] private string _statsText = "Tx 0  Err 0";

    [ObservableProperty] private bool _isConnected;

    [ObservableProperty] private bool _isPolling;

    [ObservableProperty] private bool _isFloating;

    [ObservableProperty] private string? _lastError;

    [ObservableProperty] private RegisterCellViewModel? _selectedCell;

    public int DocumentNumber => _documentNumber;

    public ConnectionSettings Connection { get; private set; }

    public PollDefinition Definition { get; private set; }

    public void ApplyConnection(ConnectionSettings settings)
    {
        Connection = settings.Clone();
        if (string.IsNullOrWhiteSpace(Connection.DisplayName))
        {
            Connection.DisplayName = $"Conn {_documentNumber}";
        }

        _engine.Configure(Connection, Definition);
        UpdateTitle();
        RefreshStatus();
    }

    public void ApplyDefinition(PollDefinition definition)
    {
        Definition = definition.Clone();
        _engine.Configure(Connection, Definition);
        RebuildCellVms();
        UpdateTitle();
        RefreshStatus();
    }

    public WorkspaceDocument ToWorkspaceDocument() => new()
    {
        Title = Title,
        Connection = Connection.Clone(),
        Definition = Definition.Clone(),
        CellNames = Cells.Select(c => c.Name).ToList()
    };

    public void LoadFromWorkspace(WorkspaceDocument document)
    {
        Title = document.Title;
        Connection = document.Connection.Clone();
        Definition = document.Definition.Clone();
        _engine.Configure(Connection, Definition);
        RebuildCellVms();
        for (var i = 0; i < Cells.Count && i < document.CellNames.Count; i++)
        {
            Cells[i].Name = document.CellNames[i];
            Cells[i].Cell.Name = document.CellNames[i];
        }

        RefreshStatus();
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        try
        {
            await _engine.ConnectAsync();
            if (Definition.PollingEnabled)
            {
                _engine.StartPolling();
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }

        RefreshStatus();
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        await _engine.DisconnectAsync();
        RefreshStatus();
    }

    [RelayCommand]
    private void StartPolling()
    {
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
        if (SelectedCell is null)
        {
            throw new InvalidOperationException("Select a cell first.");
        }

        if (!RegisterFormatter.TryParseWriteValue(text, SelectedCell.Format, out var registers))
        {
            throw new FormatException("Could not parse value for the selected display format.");
        }

        await _engine.WriteAsync(SelectedCell.Address, registers, Definition.IsCoilOrDiscrete);
        await _engine.PollOnceAsync();
    }

    public void SetCellFormat(DisplayFormat format)
    {
        if (SelectedCell is null)
        {
            return;
        }

        SelectedCell.Cell.Format = format;
        SelectedCell.Format = format;
    }

    public async ValueTask DisposeAsync() => await _engine.DisposeAsync();

    private void RebuildCellVms()
    {
        Cells.Clear();
        foreach (var cell in _engine.Cells)
        {
            Cells.Add(new RegisterCellViewModel(cell));
        }
    }

    private void RefreshCells()
    {
        foreach (var vm in Cells)
        {
            vm.SyncFromModel();
        }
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
                : "Connected (idle)";
        StatsText = $"Tx {_engine.TxCount}  Err {_engine.ErrorCount}  {_engine.LastDuration.TotalMilliseconds:0} ms";
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        Title = $"{Connection.Summarize()} | ID {Definition.SlaveId} | FC{(byte)Definition.Function:X2} @{Definition.Address}";
        TabTitle = $"Poll {_documentNumber} · {Connection.Summarize()} · ID {Definition.SlaveId}";
    }
}
