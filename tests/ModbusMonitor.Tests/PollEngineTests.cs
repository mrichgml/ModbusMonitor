using ModbusMonitor.Core.Display;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Models;
using ModbusMonitor.Core.Polling;
using ModbusMonitor.Core.Transport;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class PollEngineTests
{
    [TestMethod]
    public void Configure_Builds_Cells_For_Quantity()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { DisplayName = "fake" },
            new PollDefinition { Address = 10, Quantity = 5, Function = ModbusFunction.ReadHoldingRegisters });

        Assert.AreEqual(5, engine.Cells.Count);
        Assert.AreEqual((ushort)10, engine.Cells[0].Address);
        Assert.AreEqual((ushort)14, engine.Cells[4].Address);
    }

    [TestMethod]
    public void Configure_Same_Layout_Keeps_Cell_Instances()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        var definition = new PollDefinition
        {
            Address = 0,
            Quantity = 4,
            Function = ModbusFunction.ReadHoldingRegisters
        };
        engine.Configure(new ConnectionSettings { Host = "127.0.0.1" }, definition);
        var first = engine.Cells[0];

        var rebuilt = engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1", Port = 502 },
            definition);

        Assert.IsFalse(rebuilt);
        Assert.AreSame(first, engine.Cells[0]);
    }

    [TestMethod]
    public async Task PollOnce_Updates_Same_Cells_After_Reconnect_Configure()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        var connection = new ConnectionSettings { Host = "127.0.0.1", Port = 502 };
        var definition = new PollDefinition
        {
            Address = 0,
            Quantity = 3,
            Function = ModbusFunction.ReadHoldingRegisters
        };

        engine.Configure(connection, definition);
        var observed = engine.Cells[1];
        await engine.ConnectAsync();

        // Mimic Connect command: Configure again without layout change.
        Assert.IsFalse(engine.Configure(connection, definition));
        await engine.PollOnceAsync();

        Assert.AreSame(observed, engine.Cells[1]);
        Assert.AreEqual((ushort)1, observed.RawValue);
        Assert.AreNotEqual("—", observed.DisplayValue);
        Assert.AreEqual("1", observed.FormattedValue);
    }

    [TestMethod]
    public async Task PollOnce_Keeps_FormattedValue_When_Value_Name_Replaces_Display()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition
            {
                Quantity = 2,
                Function = ModbusFunction.ReadHoldingRegisters,
                ValueNames = [new() { Value = 0, Name = "Off" }, new() { Value = 1, Name = "On" }]
            });

        await engine.ConnectAsync();
        await engine.PollOnceAsync();

        Assert.AreEqual("Off", engine.Cells[0].DisplayValue);
        Assert.AreEqual("0", engine.Cells[0].FormattedValue);
        Assert.AreEqual("On", engine.Cells[1].DisplayValue);
        Assert.AreEqual("1", engine.Cells[1].FormattedValue);
    }

    [TestMethod]
    public void Configure_Quantity_Change_Preserves_Highlight_On_Kept_Cells()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition { Quantity = 2, Function = ModbusFunction.ReadHoldingRegisters });
        engine.Cells[0].BackgroundHex = "#FFF3B0";
        engine.Cells[0].Name = "Temp";
        engine.Cells[0].WatchValue = "42";

        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition { Quantity = 4, Function = ModbusFunction.ReadHoldingRegisters });

        Assert.AreEqual(4, engine.Cells.Count);
        Assert.AreEqual("#FFF3B0", engine.Cells[0].BackgroundHex);
        Assert.AreEqual("Temp", engine.Cells[0].Name);
        Assert.AreEqual("42", engine.Cells[0].WatchValue);
        Assert.AreEqual(string.Empty, engine.Cells[2].BackgroundHex);
    }

    [TestMethod]
    public async Task WriteAsync_Sends_Registers_To_Session()
    {
        var factory = new FakeSessionFactory();
        var engine = new PollEngine(factory);
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition { Quantity = 3, Function = ModbusFunction.ReadHoldingRegisters });
        await engine.ConnectAsync();

        await engine.WriteAsync(2, [4242], coils: false);

        Assert.AreEqual(1, factory.LastSession!.SingleRegisterWrites.Count);
        Assert.AreEqual((ushort)2, factory.LastSession.SingleRegisterWrites[0].Address);
        Assert.AreEqual((ushort)4242, factory.LastSession.SingleRegisterWrites[0].Value);
    }

    [TestMethod]
    public async Task Polling_Pauses_When_Watch_Matches()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition
            {
                Quantity = 4,
                ScanRateMs = 5000,
                Function = ModbusFunction.ReadHoldingRegisters
            });
        engine.Cells[2].WatchValue = "2";
        engine.Cells[2].Name = "Debug";

        var hit = new TaskCompletionSource<RegisterWatchHit>(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.WatchHit += (_, e) => hit.TrySetResult(e);

        await engine.ConnectAsync();
        engine.StartPolling();

        var completed = await Task.WhenAny(hit.Task, Task.Delay(3000));
        Assert.AreSame(hit.Task, completed);
        var match = hit.Task.Result.Matches.Single();
        Assert.AreEqual((ushort)2, match.Address);
        Assert.AreEqual("Debug", match.Name);
        Assert.AreEqual("2", match.DisplayValue);
        Assert.IsTrue(hit.Task.Result.StoppedPolling);
        Assert.AreEqual("2", engine.Cells[2].WatchValue);

        await engine.StopPollingAsync();
        Assert.IsFalse(engine.IsPolling);
        Assert.AreEqual(1, engine.TxCount);
    }

    [TestMethod]
    public async Task Polling_Continues_When_Watch_Misses()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition
            {
                Quantity = 3,
                ScanRateMs = 5000,
                Function = ModbusFunction.ReadHoldingRegisters
            });
        engine.Cells[0].WatchValue = "99";
        var hits = 0;
        var updated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.WatchHit += (_, _) => Interlocked.Increment(ref hits);
        engine.CellsUpdated += (_, _) => updated.TrySetResult();

        await engine.ConnectAsync();
        engine.StartPolling();
        var completed = await Task.WhenAny(updated.Task, Task.Delay(3000));
        Assert.AreSame(updated.Task, completed);
        await Task.Delay(50);

        Assert.AreEqual(0, hits);
        Assert.IsTrue(engine.IsPolling);
        await engine.StopPollingAsync();
    }

    [TestMethod]
    public async Task PollOnce_Reports_Watch_Without_Stopping_A_Loop()
    {
        var engine = new PollEngine(new FakeSessionFactory());
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition { Quantity = 2, Function = ModbusFunction.ReadHoldingRegisters });
        engine.Cells[1].WatchValue = "1";
        RegisterWatchHit? hit = null;
        engine.WatchHit += (_, e) => hit = e;

        await engine.ConnectAsync();
        await engine.PollOnceAsync();

        Assert.IsNotNull(hit);
        Assert.IsFalse(hit.StoppedPolling);
        Assert.AreEqual((ushort)1, hit.Matches[0].Address);
        Assert.IsFalse(engine.IsPolling);
    }

    [TestMethod]
    public async Task Connection_And_Run_Times_Follow_The_Session_Clock()
    {
        var now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
        var engine = new PollEngine(new FakeSessionFactory(), () => now);
        engine.Configure(
            new ConnectionSettings { Host = "127.0.0.1" },
            new PollDefinition
            {
                Quantity = 1,
                ScanRateMs = 60_000,
                PollingEnabled = true,
                Function = ModbusFunction.ReadHoldingRegisters
            });

        Assert.AreEqual(TimeSpan.Zero, engine.ConnectionTime);
        Assert.AreEqual(TimeSpan.Zero, engine.RunTime);

        await engine.ConnectAsync();
        now = now.AddMinutes(2);
        Assert.AreEqual(TimeSpan.FromMinutes(2), engine.ConnectionTime);
        Assert.AreEqual(TimeSpan.Zero, engine.RunTime);

        engine.StartPolling();
        now = now.AddSeconds(30);
        Assert.AreEqual(TimeSpan.FromSeconds(30), engine.RunTime);

        await engine.StopPollingAsync();
        now = now.AddSeconds(10);
        Assert.AreEqual(TimeSpan.FromSeconds(30), engine.RunTime);
        Assert.AreEqual(TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(40), engine.ConnectionTime);

        engine.StartPolling();
        now = now.AddSeconds(5);
        Assert.AreEqual(TimeSpan.FromSeconds(35), engine.RunTime);
        await engine.StopPollingAsync();

        await engine.DisconnectAsync();
        now = now.AddHours(1);
        Assert.AreEqual(TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(45), engine.ConnectionTime);
        Assert.AreEqual(TimeSpan.FromSeconds(35), engine.RunTime);

        await engine.ConnectAsync();
        Assert.AreEqual(TimeSpan.Zero, engine.ConnectionTime);
        Assert.AreEqual(TimeSpan.Zero, engine.RunTime);
        await engine.DisposeAsync();
    }

    [TestMethod]
    public void FormatElapsed_Uses_Total_Hours()
    {
        Assert.AreEqual("00:00:00", PollEngine.FormatElapsed(TimeSpan.Zero));
        Assert.AreEqual("00:01:30", PollEngine.FormatElapsed(TimeSpan.FromSeconds(90)));
        Assert.AreEqual("26:00:00", PollEngine.FormatElapsed(TimeSpan.FromHours(26)));
        Assert.AreEqual("00:00:00", PollEngine.FormatElapsed(TimeSpan.FromSeconds(-5)));
    }

    private sealed class FakeSessionFactory : IModbusSessionFactory
    {
        public FakeSession? LastSession { get; private set; }

        public IModbusSession Create(ConnectionSettings settings)
        {
            LastSession = new FakeSession(settings);
            return LastSession;
        }
    }

    private sealed class FakeSession : IModbusSession
    {
        public FakeSession(ConnectionSettings settings) => Settings = settings;

        public bool IsConnected { get; private set; }

        public ConnectionSettings Settings { get; }

        public Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task DisconnectAsync()
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task<PollResult> ReadAsync(PollDefinition definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(PollResult.Ok(Enumerable.Range(0, definition.Quantity).Select(i => (ushort)i).ToArray(), TimeSpan.FromMilliseconds(1)));

        public Task WriteSingleCoilAsync(byte slaveId, ushort address, bool value, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public List<(ushort Address, ushort Value)> SingleRegisterWrites { get; } = [];

        public Task WriteSingleRegisterAsync(byte slaveId, ushort address, ushort value, CancellationToken cancellationToken = default)
        {
            SingleRegisterWrites.Add((address, value));
            return Task.CompletedTask;
        }

        public Task WriteMultipleCoilsAsync(byte slaveId, ushort address, bool[] values, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task WriteMultipleRegistersAsync(byte slaveId, ushort address, ushort[] values, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task MaskWriteRegisterAsync(byte slaveId, ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<ushort[]> ReadWriteMultipleRegistersAsync(
            byte slaveId,
            ushort readAddress,
            ushort readQuantity,
            ushort writeAddress,
            ushort[] writeValues,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Enumerable.Range(0, readQuantity).Select(i => (ushort)i).ToArray());

        public Task<ushort> DiagnosticsAsync(byte slaveId, ushort subFunction, ushort data, CancellationToken cancellationToken = default) =>
            Task.FromResult(data);

        public Task<IReadOnlyList<string>> ReadDeviceIdentificationAsync(byte slaveId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
