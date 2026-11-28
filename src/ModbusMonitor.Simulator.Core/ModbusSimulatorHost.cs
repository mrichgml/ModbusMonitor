using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using NModbus;
using NModbus.Data;
using NModbus.Device;
using NModbus.Serial;

namespace ModbusMonitor.Simulator.Core;

/// <summary>
/// Configurable NModbus slave listener (TCP, UDP, or serial RTU).
/// </summary>
public sealed class ModbusSimulatorHost : IAsyncDisposable
{
    private readonly ModbusFactory _factory = new();
    private readonly object _gate = new();

    private SimulatorConfig? _config;
    private SlaveDataStore? _dataStore;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private IDisposable? _network;
    private TcpListener? _tcpListener;
    private UdpClient? _udpClient;
    private SerialPort? _serialPort;
    private SerialPortAdapter? _serialAdapter;
    private bool _disposed;

    public bool IsRunning { get; private set; }

    public int? BoundPort { get; private set; }

    public SlaveDataStore DataStore =>
        _dataStore ?? throw new InvalidOperationException("Simulator is not running.");

    public SimulatorConfig Config =>
        _config?.Clone() ?? throw new InvalidOperationException("Simulator is not running.");

    public string? StatusMessage { get; private set; }

    public async Task StartAsync(SimulatorConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        ObjectDisposedException.ThrowIf(_disposed, this);

        lock (_gate)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("Simulator is already running.");
            }
        }

        await StopAsync().ConfigureAwait(false);

        _config = config.Clone();
        _dataStore = SlaveDataStoreFactory.Create(_config);
        _cts = new CancellationTokenSource();

        try
        {
            switch (_config.Transport)
            {
                case SimulatorTransport.Tcp:
                    await StartTcpAsync(_config, cancellationToken).ConfigureAwait(false);
                    break;
                case SimulatorTransport.Udp:
                    StartUdp(_config);
                    break;
                case SimulatorTransport.SerialRtu:
                    StartSerialRtu(_config);
                    break;
                default:
                    throw new NotSupportedException($"Transport {_config.Transport} is not supported.");
            }

            AddSlave(_config.UnitId, _dataStore);
            _listenTask = GetListenNetwork().ListenAsync(_cts.Token);
            IsRunning = true;
            StatusMessage = DescribeEndpoint(_config);
        }
        catch
        {
            await StopCoreAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task StopAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await StopCoreAsync().ConfigureAwait(false);
    }

    private async Task StopCoreAsync()
    {
        Task? listenTask = null;
        CancellationTokenSource? cts = null;

        lock (_gate)
        {
            if (!IsRunning && _network is null && _tcpListener is null && _udpClient is null && _serialPort is null)
            {
                return;
            }

            listenTask = _listenTask;
            cts = _cts;
            IsRunning = false;
            BoundPort = null;
            StatusMessage = null;
        }

        if (cts is not null)
        {
            try
            {
                await cts.CancelAsync().ConfigureAwait(false);
            }
            catch
            {
                // ignore
            }
        }

        try
        {
            _network?.Dispose();
        }
        catch
        {
            // ignore
        }

        try
        {
            _tcpListener?.Stop();
        }
        catch
        {
            // ignore
        }

        try
        {
            _udpClient?.Dispose();
        }
        catch
        {
            // ignore
        }

        try
        {
            _serialPort?.Dispose();
        }
        catch
        {
            // ignore
        }

        _serialAdapter = null;
        _network = null;
        _tcpListener = null;
        _udpClient = null;
        _serialPort = null;
        _dataStore = null;
        _config = null;
        _listenTask = null;

        if (listenTask is not null)
        {
            try
            {
                await listenTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // expected
            }
            catch
            {
                // ignore shutdown races
            }
        }

        cts?.Dispose();
        _cts = null;
    }

    private async Task StartTcpAsync(SimulatorConfig config, CancellationToken cancellationToken)
    {
        var address = ResolveAddress(config.ListenAddress);
        _tcpListener = new TcpListener(address, config.Port);
        _tcpListener.Start();
        _network = _factory.CreateSlaveNetwork(_tcpListener);
        BoundPort = ((IPEndPoint)_tcpListener.LocalEndpoint).Port;
        await Task.CompletedTask.ConfigureAwait(false);
    }

    private void StartUdp(SimulatorConfig config)
    {
        var address = ResolveAddress(config.ListenAddress);
        _udpClient = config.Port == 0
            ? new UdpClient(new IPEndPoint(address, 0))
            : new UdpClient(new IPEndPoint(address, config.Port));
        _network = _factory.CreateSlaveNetwork(_udpClient);
        BoundPort = ((IPEndPoint)_udpClient.Client.LocalEndPoint!).Port;
    }

    private void StartSerialRtu(SimulatorConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.SerialPortName))
        {
            throw new InvalidOperationException("Serial port name is required for RTU transport.");
        }

        _serialPort = new SerialPort(config.SerialPortName, config.BaudRate, config.SerialParity, config.DataBits, config.SerialStopBits)
        {
            ReadTimeout = 1000,
            WriteTimeout = 1000
        };
        _serialPort.Open();
        _serialAdapter = new SerialPortAdapter(_serialPort);
        _network = _factory.CreateRtuSlaveNetwork(_serialAdapter);
        BoundPort = null;
    }

    private void AddSlave(byte unitId, SlaveDataStore store)
    {
        var slave = _factory.CreateSlave(unitId, store);
        switch (_network)
        {
            case IModbusSlaveNetwork slaveNetwork:
                slaveNetwork.AddSlave(slave);
                break;
            default:
                throw new InvalidOperationException("Unexpected slave network type.");
        }
    }

    private IModbusSlaveNetwork GetListenNetwork() =>
        _network as IModbusSlaveNetwork
        ?? throw new InvalidOperationException("Slave network is not initialized.");

    private static IPAddress ResolveAddress(string listenAddress)
    {
        if (string.Equals(listenAddress, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return IPAddress.Loopback;
        }

        if (IPAddress.TryParse(listenAddress, out var parsed))
        {
            return parsed;
        }

        var addresses = Dns.GetHostAddresses(listenAddress);
        return addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
            ?? addresses.FirstOrDefault()
            ?? throw new InvalidOperationException($"Could not resolve listen address '{listenAddress}'.");
    }

    private static string DescribeEndpoint(SimulatorConfig config) => config.Transport switch
    {
        SimulatorTransport.Tcp => $"TCP {config.ListenAddress}:{config.Port}",
        SimulatorTransport.Udp => $"UDP {config.ListenAddress}:{config.Port}",
        SimulatorTransport.SerialRtu => $"RTU {config.SerialPortName} @ {config.BaudRate} baud",
        _ => config.Transport.ToString()
    };

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await StopCoreAsync().ConfigureAwait(false);
    }
}