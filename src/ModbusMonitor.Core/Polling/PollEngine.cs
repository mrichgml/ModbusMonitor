using ModbusMonitor.Core.Display;
using ModbusMonitor.Core.Formatting;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Core.Polling;

/// <summary>
/// Periodic poll loop for a single MDI document (read or optional write-cycle later).
/// </summary>
public sealed class PollEngine : IAsyncDisposable
{
    private readonly IModbusSessionFactory _sessionFactory;
    private readonly Func<DateTimeOffset> _clock;
    private readonly object _sync = new();
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private IModbusSession? _session;
    private ushort[] _lastRegisters = [];
    private DateTimeOffset? _connectedAt;
    private DateTimeOffset? _runStartedAt;
    private TimeSpan _connectionAccumulated;
    private TimeSpan _runAccumulated;

    public PollEngine(IModbusSessionFactory sessionFactory, Func<DateTimeOffset>? clock = null)
    {
        _sessionFactory = sessionFactory;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public ConnectionSettings Connection { get; private set; } = new();

    public PollDefinition Definition { get; private set; } = new();

    public IReadOnlyList<RegisterCell> Cells { get; private set; } = [];

    public bool IsConnected => _session?.IsConnected == true;

    /// <summary>Live session for tools such as address/slave scan (null when disconnected).</summary>
    public IModbusSession? ActiveSession => _session;

    public bool IsPolling { get; private set; }

    public long TxCount { get; private set; }

    public long ErrorCount { get; private set; }

    public string? LastError { get; private set; }

    public TimeSpan LastDuration { get; private set; }

    /// <summary>How long the current connection has been open. Frozen after disconnect until the next connect.</summary>
    public TimeSpan ConnectionTime => Elapsed(_connectedAt, _connectionAccumulated);

    /// <summary>How long polling has been active during the current connection. Paused while polling is stopped.</summary>
    public TimeSpan RunTime => Elapsed(_runStartedAt, _runAccumulated);

    /// <summary>Formats a duration as hours:minutes:seconds, with hours allowed to pass 24.</summary>
    public static string FormatElapsed(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            value = TimeSpan.Zero;
        }

        var seconds = (long)value.TotalSeconds;
        var hours = seconds / 3600;
        var minutes = (seconds % 3600) / 60;
        var secs = seconds % 60;
        return $"{hours:00}:{minutes:00}:{secs:00}";
    }

    public event EventHandler? StateChanged;

    public event EventHandler? CellsUpdated;

    /// <summary>Raised after a successful read when one or more cell watches match.</summary>
    public event EventHandler<RegisterWatchHit>? WatchHit;

    /// <summary>
    /// Applies connection/definition. Rebuilds the cell list only when layout identity changes
    /// (quantity, base address, function, or address mode) so UI bindings keep observing live cells.
    /// </summary>
    /// <returns><c>true</c> when <see cref="Cells"/> instances were replaced.</returns>
    public bool Configure(ConnectionSettings connection, PollDefinition definition)
    {
        var previous = Definition;
        var next = definition.Clone();
        var rebuild = Cells.Count == 0
                      || Cells.Count != next.Quantity
                      || previous.Address != next.Address
                      || previous.Function != next.Function
                      || previous.AddressMode != next.AddressMode;

        Connection = connection.Clone();
        Definition = next;
        if (rebuild)
        {
            RebuildCells();
        }

        RaiseState();
        return rebuild;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await StopPollingAsync().ConfigureAwait(false);

        if (_session is not null)
        {
            await _session.DisposeAsync().ConfigureAwait(false);
            _session = null;
        }

        _session = _sessionFactory.Create(Connection);
        await _session.ConnectAsync(cancellationToken).ConfigureAwait(false);
        BeginConnection();
        RaiseState();
    }

    public async Task DisconnectAsync()
    {
        await StopPollingAsync().ConfigureAwait(false);
        FreezeConnection();
        if (_session is not null)
        {
            await _session.DisposeAsync().ConfigureAwait(false);
            _session = null;
        }

        RaiseState();
    }

    public void StartPolling()
    {
        if (_session is null || !Definition.PollingEnabled)
        {
            return;
        }

        if (_loop is { IsCompleted: false })
        {
            return;
        }

        if (_cts is not null)
        {
            _cts.Dispose();
            _cts = null;
            _loop = null;
        }

        _cts = new CancellationTokenSource();
        IsPolling = true;
        BeginRun();
        RaiseState();
        _loop = Task.Run(() => RunLoopAsync(_cts.Token));
    }

    public async Task StopPollingAsync()
    {
        var cts = _cts;
        var loop = _loop;
        if (cts is null)
        {
            EndRun();
            IsPolling = false;
            return;
        }

        cts.Cancel();
        try
        {
            if (loop is not null)
            {
                await loop.ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // expected
        }
        finally
        {
            if (ReferenceEquals(_cts, cts))
            {
                cts.Dispose();
                _cts = null;
                _loop = null;
                EndRun();
                IsPolling = false;
            }

            RaiseState();
        }
    }

    public async Task PollOnceAsync(CancellationToken cancellationToken = default)
    {
        if (_session is null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        var result = await _session.ReadAsync(Definition, cancellationToken).ConfigureAwait(false);
        PublishWatch(ApplyResult(result), stoppedPolling: false);
    }

    public async Task WriteAsync(ushort address, ushort[] values, bool coils, CancellationToken cancellationToken = default)
    {
        if (_session is null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        if (coils)
        {
            var bits = values.Select(v => v != 0).ToArray();
            if (bits.Length == 1)
            {
                await _session.WriteSingleCoilAsync(Definition.SlaveId, address, bits[0], cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _session.WriteMultipleCoilsAsync(Definition.SlaveId, address, bits, cancellationToken).ConfigureAwait(false);
            }
        }
        else if (values.Length == 1)
        {
            await _session.WriteSingleRegisterAsync(Definition.SlaveId, address, values[0], cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _session.WriteMultipleRegistersAsync(Definition.SlaveId, address, values, cancellationToken).ConfigureAwait(false);
        }

        TxCount++;
        RaiseState();
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync().ConfigureAwait(false);
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var started = DateTime.UtcNow;
            try
            {
                if (_session is null)
                {
                    break;
                }

                var result = await _session.ReadAsync(Definition, cancellationToken).ConfigureAwait(false);
                var matches = ApplyResult(result);

                if (!result.Success && Definition.DisableOnError)
                {
                    IsPolling = false;
                    RaiseState();
                    break;
                }

                if (matches.Count > 0)
                {
                    PublishWatch(matches, stoppedPolling: true);
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                ErrorCount++;
                RaiseState();
                if (Definition.DisableOnError)
                {
                    IsPolling = false;
                    RaiseState();
                    break;
                }
            }

            var elapsed = DateTime.UtcNow - started;
            var delay = Math.Max(0, Definition.ScanRateMs - (int)elapsed.TotalMilliseconds);
            delay = Math.Max(delay, Connection.DelayBetweenPollsMs);
            if (delay > 0)
            {
                try
                {
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        EndRun();
        IsPolling = false;
        RaiseState();
    }

    private TimeSpan Elapsed(DateTimeOffset? startedAt, TimeSpan accumulated) =>
        startedAt is { } start ? accumulated + (_clock() - start) : accumulated;

    private void BeginConnection()
    {
        _connectionAccumulated = TimeSpan.Zero;
        _runAccumulated = TimeSpan.Zero;
        _runStartedAt = null;
        _connectedAt = _clock();
    }

    private void FreezeConnection()
    {
        if (_connectedAt is { } start)
        {
            _connectionAccumulated += _clock() - start;
            _connectedAt = null;
        }

        EndRun();
    }

    private void BeginRun()
    {
        if (_runStartedAt is null)
        {
            _runStartedAt = _clock();
        }
    }

    private void EndRun()
    {
        if (_runStartedAt is null)
        {
            return;
        }

        _runAccumulated += _clock() - _runStartedAt.Value;
        _runStartedAt = null;
    }

    private IReadOnlyList<RegisterWatchMatch> ApplyResult(PollResult result)
    {
        TxCount++;
        LastDuration = result.Duration;

        if (!result.Success)
        {
            ErrorCount++;
            LastError = result.ErrorMessage;
            foreach (var cell in Cells)
            {
                cell.HasError = true;
            }

            RaiseState();
            CellsUpdated?.Invoke(this, EventArgs.Empty);
            return [];
        }

        LastError = null;
        lock (_sync)
        {
            if (Definition.IsCoilOrDiscrete)
            {
                for (var i = 0; i < Cells.Count && i < result.Bits.Length; i++)
                {
                    var cell = Cells[i];
                    cell.BoolValue = result.Bits[i];
                    cell.RawValue = (ushort)(result.Bits[i] ? 1 : 0);
                    var formatted = RegisterFormatter.Format([], i, cell.Format, bitValue: result.Bits[i], scale: cell.Scale, offset: cell.Offset);
                    ApplyDisplayStyle(cell, cell.RawValue, formatted);
                    cell.HasError = false;
                    cell.LastUpdated = result.Timestamp;
                }
            }
            else
            {
                _lastRegisters = result.Registers.ToArray();
                RegisterGroupDisplay.Apply(
                    Cells,
                    _lastRegisters,
                    Definition.RegisterStride,
                    Definition.ValueNames,
                    Definition.ColorRules,
                    result.Timestamp);
            }
        }

        RaiseState();
        CellsUpdated?.Invoke(this, EventArgs.Empty);
        return RegisterWatch.Find(Cells);
    }

    private void PublishWatch(IReadOnlyList<RegisterWatchMatch> matches, bool stoppedPolling)
    {
        if (matches.Count == 0)
        {
            return;
        }

        WatchHit?.Invoke(this, new RegisterWatchHit
        {
            Matches = matches,
            StoppedPolling = stoppedPolling
        });
    }

    /// <summary>Re-apply display formats to the last polled words (after a format change).</summary>
    public void RepaintRegisterDisplay()
    {
        if (Definition.IsCoilOrDiscrete || Cells.Count == 0)
        {
            return;
        }

        RegisterGroupDisplay.Apply(
            Cells,
            _lastRegisters,
            Definition.RegisterStride,
            Definition.ValueNames,
            Definition.ColorRules,
            DateTimeOffset.Now);
        CellsUpdated?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildCells()
    {
        var previous = Cells;
        var cells = new List<RegisterCell>(Definition.Quantity);
        for (var i = 0; i < Definition.Quantity; i++)
        {
            var prior = i < previous.Count ? previous[i] : null;
            cells.Add(new RegisterCell
            {
                Index = i,
                Address = (ushort)(Definition.Address + i),
                Format = prior?.Format
                         ?? (Definition.IsCoilOrDiscrete
                             ? Enums.DisplayFormat.Boolean
                             : Definition.DefaultDisplayFormat),
                Name = prior?.Name ?? string.Empty,
                Scale = prior?.Scale ?? 1.0,
                Offset = prior?.Offset ?? 0,
                DisplayValue = "—",
                FormattedValue = "—",
                BackgroundHex = prior?.BackgroundHex ?? string.Empty,
                WatchValue = prior?.WatchValue ?? string.Empty
            });
        }

        Cells = cells;
        CellsUpdated?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyDisplayStyle(RegisterCell cell, double numeric, string formatted)
    {
        cell.FormattedValue = formatted;
        cell.DisplayValue = DisplayStyleResolver.ResolveLabel(numeric, formatted, Definition.ValueNames);
        cell.ForegroundHex = DisplayStyleResolver.ResolveForeground(numeric, Definition.ColorRules);
    }

    private void RaiseState() => StateChanged?.Invoke(this, EventArgs.Empty);
}
