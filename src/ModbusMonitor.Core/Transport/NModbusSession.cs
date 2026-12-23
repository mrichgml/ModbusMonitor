using System.Diagnostics;
using System.IO.Ports;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using ModbusMonitor.Core.Enums;
using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;
using NModbus;
using NModbus.Device;
using NModbus.IO;
using NModbus.Serial;

namespace ModbusMonitor.Core.Transport;

/// <summary>
/// NModbus-backed session. One instance per MDI window connection.
/// </summary>
public sealed class NModbusSession : IModbusSession
{
    private readonly TrafficLog _traffic;
    private readonly ModbusFactory _factory = new();
    private readonly SemaphoreSlim _gate = new(1, 1);

    private IModbusMaster? _master;
    private TcpClient? _tcpClient;
    private UdpClient? _udpClient;
    private SerialPort? _serialPort;
    private SerialPortAdapter? _serialAdapter;
    private IStreamResource? _streamResource;
    private SslStream? _sslStream;
    private IDisposable? _serialLease;
    private bool _disposed;

    public NModbusSession(ConnectionSettings settings, TrafficLog traffic)
    {
        Settings = settings.Clone();
        _traffic = traffic;
    }

    public ConnectionSettings Settings { get; }

    public bool IsConnected => _master is not null;

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await DisconnectCoreAsync().ConfigureAwait(false);

            switch (Settings.ConnectionType)
            {
                case ConnectionType.TcpIp:
                    await ConnectTcpAsync(cancellationToken).ConfigureAwait(false);
                    break;
                case ConnectionType.TcpIpSecure:
                    await ConnectTcpSecureAsync(cancellationToken).ConfigureAwait(false);
                    break;
                case ConnectionType.UdpIp:
                    ConnectUdp();
                    break;
                case ConnectionType.SerialRtu:
                    ConnectSerial(rtu: true);
                    break;
                case ConnectionType.SerialAscii:
                    ConnectSerial(rtu: false);
                    break;
                case ConnectionType.RtuOverTcp:
                    await ConnectFramedOverTcpAsync(rtu: true, cancellationToken).ConfigureAwait(false);
                    break;
                case ConnectionType.AsciiOverTcp:
                    await ConnectFramedOverTcpAsync(rtu: false, cancellationToken).ConfigureAwait(false);
                    break;
                case ConnectionType.RtuOverUdp:
                    ConnectFramedOverUdp(rtu: true);
                    break;
                case ConnectionType.AsciiOverUdp:
                    ConnectFramedOverUdp(rtu: false);
                    break;
                default:
                    throw new NotSupportedException($"Connection type {Settings.ConnectionType} is not supported yet.");
            }

            if (_master?.Transport is not null)
            {
                _master.Transport.ReadTimeout = Settings.ResponseTimeoutMs;
                _master.Transport.WriteTimeout = Settings.ResponseTimeoutMs;
                // A debugger pause on the server leaves its replies in the socket.
                // When it resumes they arrive with older transaction ids. Skip every
                // older id and keep reading until the request we just sent is answered,
                // or the read times out. A newer id is still an error.
                _master.Transport.RetryOnOldResponseThreshold = ushort.MaxValue;
            }

            Log("SYS", $"Connected ({Settings.Summarize()})", false);
        }
        catch (Exception ex)
        {
            await DisconnectCoreAsync().ConfigureAwait(false);
            Log("ERR", $"Connect failed: {ex.Message}", true);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await DisconnectCoreAsync().ConfigureAwait(false);
            Log("SYS", "Disconnected", false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<PollResult> ReadAsync(PollDefinition definition, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var sw = Stopwatch.StartNew();
        try
        {
            EnsureConnected();
            var master = _master!;
            var slave = definition.SlaveId;
            var address = definition.Address;
            var quantity = definition.Quantity;
            var wireQuantity = definition.WireQuantity;

            var qtyLabel = wireQuantity == quantity
                ? $"qty={quantity}"
                : $"qty={quantity} wire={wireQuantity} (Enron/Daniel)";
            Log("TX", $"FC{(byte)definition.Function:X2} slave={slave} addr={address} {qtyLabel}", false);

            PollResult result = definition.Function switch
            {
                ModbusFunction.ReadCoils => PollResult.Ok(
                    await Task.Run(() => master.ReadCoils(slave, address, quantity), cancellationToken).ConfigureAwait(false),
                    sw.Elapsed),
                ModbusFunction.ReadDiscreteInputs => PollResult.Ok(
                    await Task.Run(() => master.ReadInputs(slave, address, quantity), cancellationToken).ConfigureAwait(false),
                    sw.Elapsed),
                ModbusFunction.ReadHoldingRegisters => PollResult.Ok(
                    await Task.Run(() => master.ReadHoldingRegisters(slave, address, wireQuantity), cancellationToken).ConfigureAwait(false),
                    sw.Elapsed),
                ModbusFunction.ReadInputRegisters => PollResult.Ok(
                    await Task.Run(() => master.ReadInputRegisters(slave, address, wireQuantity), cancellationToken).ConfigureAwait(false),
                    sw.Elapsed),
                _ => PollResult.Fail($"Function {definition.Function} is not a read function.", sw.Elapsed)
            };

            if (result.Success)
            {
                var preview = definition.IsCoilOrDiscrete
                    ? string.Join(",", result.Bits.Select(b => b ? "1" : "0"))
                    : string.Join(",", result.Registers.Select(r => r.ToString("X4")));
                Log("RX", $"OK ({sw.ElapsedMilliseconds} ms) [{preview}]", false);
            }

            return result;
        }
        catch (Exception ex)
        {
            var message = ModbusExceptionFormatter.Format(ex);
            Log("ERR", message, true);
            return PollResult.Fail(message, sw.Elapsed);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task WriteSingleCoilAsync(byte slaveId, ushort address, bool value, CancellationToken cancellationToken = default)
    {
        await ExecuteWriteAsync(
            $"FC05 slave={slaveId} addr={address} value={(value ? 1 : 0)}",
            master => master.WriteSingleCoil(slaveId, address, value),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task WriteSingleRegisterAsync(byte slaveId, ushort address, ushort value, CancellationToken cancellationToken = default)
    {
        await ExecuteWriteAsync(
            $"FC06 slave={slaveId} addr={address} value={value}",
            master => master.WriteSingleRegister(slaveId, address, value),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task WriteMultipleCoilsAsync(byte slaveId, ushort address, bool[] values, CancellationToken cancellationToken = default)
    {
        await ExecuteWriteAsync(
            $"FC0F slave={slaveId} addr={address} qty={values.Length}",
            master => master.WriteMultipleCoils(slaveId, address, values),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task WriteMultipleRegistersAsync(byte slaveId, ushort address, ushort[] values, CancellationToken cancellationToken = default)
    {
        await ExecuteWriteAsync(
            $"FC10 slave={slaveId} addr={address} qty={values.Length}",
            master => master.WriteMultipleRegisters(slaveId, address, values),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task MaskWriteRegisterAsync(byte slaveId, ushort address, ushort andMask, ushort orMask, CancellationToken cancellationToken = default)
    {
        await ExecuteWriteAsync(
            $"FC16 slave={slaveId} addr={address} and={andMask:X4} or={orMask:X4}",
            master => InvokeRequired(master, "MaskWriteRegister", slaveId, address, andMask, orMask),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<ushort[]> ReadWriteMultipleRegistersAsync(
        byte slaveId,
        ushort readAddress,
        ushort readQuantity,
        ushort writeAddress,
        ushort[] writeValues,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureConnected();
            Log("TX", $"FC17 slave={slaveId} rd@{readAddress}x{readQuantity} wr@{writeAddress}x{writeValues.Length}", false);
            var result = await Task.Run(
                    () => _master!.ReadWriteMultipleRegisters(slaveId, readAddress, readQuantity, writeAddress, writeValues),
                    cancellationToken)
                .ConfigureAwait(false);
            Log("RX", $"OK [{string.Join(",", result.Select(r => r.ToString("X4")))}]", false);
            return result;
        }
        catch (Exception ex)
        {
            var message = ModbusExceptionFormatter.Format(ex);
            Log("ERR", message, true);
            throw new InvalidOperationException(message, ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ushort> DiagnosticsAsync(byte slaveId, ushort subFunction, ushort data, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureConnected();
            Log("TX", $"FC08 slave={slaveId} sub={subFunction} data={data}", false);
            var result = await Task.Run(
                    () => (ushort)InvokeRequired(_master!, "Diagnostics", slaveId, subFunction, data)!,
                    cancellationToken)
                .ConfigureAwait(false);
            Log("RX", $"OK data={result}", false);
            return result;
        }
        catch (Exception ex)
        {
            var message = ModbusExceptionFormatter.Format(ex);
            Log("ERR", message, true);
            throw new InvalidOperationException(message, ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<string>> ReadDeviceIdentificationAsync(byte slaveId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureConnected();
            Log("TX", $"FC2B/0E device ID slave={slaveId}", false);
            // NModbus exposes ReadDeviceIdentification on some masters; fall back to a clear error if missing.
            var master = _master!;
            var method = master.GetType().GetMethod("ReadDeviceIdentification", [typeof(byte), typeof(byte), typeof(byte)]);
            if (method is null)
            {
                throw new NotSupportedException("This NModbus build does not expose ReadDeviceIdentification (FC43/14).");
            }

            var raw = await Task.Run(() => method.Invoke(master, [slaveId, (byte)1, (byte)0]), cancellationToken)
                .ConfigureAwait(false);
            var lines = FormatDeviceId(raw);
            Log("RX", $"OK ({lines.Count} objects)", false);
            return lines;
        }
        catch (Exception ex)
        {
            var message = ModbusExceptionFormatter.Format(ex);
            Log("ERR", message, true);
            throw new InvalidOperationException(message, ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static object? InvokeRequired(IModbusMaster master, string methodName, params object[] args)
    {
        var method = master.GetType().GetMethods()
            .FirstOrDefault(m => m.Name == methodName && m.GetParameters().Length == args.Length);
        if (method is null)
        {
            throw new NotSupportedException($"This NModbus build does not expose {methodName}.");
        }

        return method.Invoke(master, args);
    }

    private static IReadOnlyList<string> FormatDeviceId(object? raw)
    {
        if (raw is null)
        {
            return ["(empty)"];
        }

        if (raw is System.Collections.IDictionary dict)
        {
            return dict.Keys.Cast<object>()
                .Select(key => $"{key}={dict[key]}")
                .ToList();
        }

        return [raw.ToString() ?? "(empty)"];
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await DisconnectAsync().ConfigureAwait(false);
        _gate.Dispose();
    }

    private async Task ExecuteWriteAsync(string tx, Action<IModbusMaster> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureConnected();
            Log("TX", tx, false);
            await Task.Run(() => action(_master!), cancellationToken).ConfigureAwait(false);
            Log("RX", "Write OK", false);
        }
        catch (Exception ex)
        {
            var message = ModbusExceptionFormatter.Format(ex);
            Log("ERR", message, true);
            throw new InvalidOperationException(message, ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ConnectTcpAsync(CancellationToken cancellationToken)
    {
        _tcpClient = new TcpClient();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(Settings.ConnectTimeoutMs);
        await _tcpClient.ConnectAsync(Settings.Host, Settings.Port, cts.Token).ConfigureAwait(false);
        _master = _factory.CreateMaster(_tcpClient);
    }

    private async Task ConnectTcpSecureAsync(CancellationToken cancellationToken)
    {
        _tcpClient = new TcpClient();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(Settings.ConnectTimeoutMs);
        await _tcpClient.ConnectAsync(Settings.Host, Settings.Port, cts.Token).ConfigureAwait(false);

        var acceptInvalid = Settings.AcceptInvalidCertificates;
        _sslStream = new SslStream(
            _tcpClient.GetStream(),
            leaveInnerStreamOpen: false,
            userCertificateValidationCallback: (_, _, _, errors) =>
                errors == SslPolicyErrors.None || acceptInvalid);

        await _sslStream.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions
            {
                TargetHost = Settings.Host,
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
            },
            cts.Token).ConfigureAwait(false);

        _streamResource = new SslStreamResource(_sslStream);
        var transport = _factory.CreateIpTransport(_streamResource);
        _master = new ModbusIpMaster(transport);
    }

    private void ConnectUdp()
    {
        _udpClient = new UdpClient();
        _udpClient.Connect(Settings.Host, Settings.Port);
        _master = _factory.CreateMaster(_udpClient);
    }

    private void ConnectSerial(bool rtu)
    {
        _serialLease?.Dispose();
        _serialLease = SerialPortGate.Acquire(Settings.PortName, Settings.Id);
        try
        {
            _serialPort = new SerialPort(Settings.PortName, Settings.BaudRate, Settings.Parity, Settings.DataBits, Settings.StopBits)
            {
                Handshake = Settings.Handshake,
                RtsEnable = Settings.RtsEnable,
                DtrEnable = Settings.DtrEnable,
                ReadTimeout = Settings.ResponseTimeoutMs,
                WriteTimeout = Settings.ResponseTimeoutMs
            };
            _serialPort.Open();
            _serialAdapter = new SerialPortAdapter(_serialPort);
            _streamResource = _serialAdapter;
            _master = rtu ? _factory.CreateRtuMaster(_serialAdapter) : _factory.CreateAsciiMaster(_serialAdapter);
        }
        catch
        {
            _serialLease.Dispose();
            _serialLease = null;
            throw;
        }
    }

    private async Task ConnectFramedOverTcpAsync(bool rtu, CancellationToken cancellationToken)
    {
        _tcpClient = new TcpClient();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(Settings.ConnectTimeoutMs);
        await _tcpClient.ConnectAsync(Settings.Host, Settings.Port, cts.Token).ConfigureAwait(false);
        _streamResource = new TcpClientAdapter(_tcpClient);
        _master = rtu ? _factory.CreateRtuMaster(_streamResource) : _factory.CreateAsciiMaster(_streamResource);
    }

    private void ConnectFramedOverUdp(bool rtu)
    {
        _udpClient = new UdpClient();
        _udpClient.Connect(Settings.Host, Settings.Port);
        _streamResource = new UdpClientAdapter(_udpClient);
        _master = rtu ? _factory.CreateRtuMaster(_streamResource) : _factory.CreateAsciiMaster(_streamResource);
    }

    private async Task DisconnectCoreAsync()
    {
        try
        {
            _master?.Dispose();
        }
        catch
        {
            // ignore dispose races
        }

        _master = null;

        _serialAdapter?.Dispose();
        _serialAdapter = null;

        try
        {
            _sslStream?.Dispose();
        }
        catch
        {
            // ignore dispose races
        }

        _sslStream = null;
        _streamResource = null;

        if (_serialPort is not null)
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }

            _serialPort.Dispose();
            _serialPort = null;
        }

        _serialLease?.Dispose();
        _serialLease = null;

        if (_tcpClient is not null)
        {
            _tcpClient.Close();
            _tcpClient.Dispose();
            _tcpClient = null;
        }

        if (_udpClient is not null)
        {
            _udpClient.Dispose();
            _udpClient = null;
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    private void EnsureConnected()
    {
        if (_master is null)
        {
            throw new InvalidOperationException("Not connected.");
        }
    }

    private void Log(string direction, string message, bool isError) =>
        _traffic.Add(new TrafficEntry
        {
            Direction = direction,
            Connection = Settings.DisplayName,
            Message = message,
            IsError = isError
        });
}
