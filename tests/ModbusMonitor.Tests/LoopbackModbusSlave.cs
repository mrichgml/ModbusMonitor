using System.Net;
using System.Net.Sockets;
using NModbus;
using NModbus.Data;

namespace ModbusMonitor.Tests;

/// <summary>
/// In-process Modbus/TCP slave bound to loopback for integration tests.
/// </summary>
internal sealed class LoopbackModbusSlave : IAsyncDisposable
{
    private readonly TcpListener _listener;
    private readonly IModbusTcpSlaveNetwork _network;
    private readonly CancellationTokenSource _cts;
    private readonly Task _listenTask;

    private LoopbackModbusSlave(
        TcpListener listener,
        IModbusTcpSlaveNetwork network,
        SlaveDataStore dataStore,
        CancellationTokenSource cts,
        Task listenTask)
    {
        _listener = listener;
        _network = network;
        DataStore = dataStore;
        _cts = cts;
        _listenTask = listenTask;
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public int Port { get; }

    public SlaveDataStore DataStore { get; }

    public static LoopbackModbusSlave Start(byte unitId = 1)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        var factory = new ModbusFactory();
        var network = factory.CreateSlaveNetwork(listener);
        var store = new SlaveDataStore();
        store.HoldingRegisters.WritePoints(0, [100, 200, 300, 400, 500]);
        store.InputRegisters.WritePoints(0, [11, 22, 33]);
        store.CoilDiscretes.WritePoints(0, [true, false, true, false]);
        network.AddSlave(factory.CreateSlave(unitId, store));

        var cts = new CancellationTokenSource();
        var listenTask = network.ListenAsync(cts.Token);
        return new LoopbackModbusSlave(listener, network, store, cts, listenTask);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _cts.CancelAsync().ConfigureAwait(false);
        }
        catch
        {
            // ignore
        }

        try
        {
            _network.Dispose();
        }
        catch
        {
            // ignore
        }

        try
        {
            _listener.Stop();
        }
        catch
        {
            // ignore
        }

        try
        {
            await _listenTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // expected
        }
        catch
        {
            // ignore shutdown races
        }

        _cts.Dispose();
    }
}
