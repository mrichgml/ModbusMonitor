using System.IO.Ports;
using ModbusMonitor.Core.Enums;

namespace ModbusMonitor.Core.Models;

/// <summary>
/// Per-window connection settings. Each MDI document owns its own connection
/// so different slaves / ports / serial lines can be monitored side by side.
/// </summary>
public sealed class ConnectionSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string DisplayName { get; set; } = "Connection";

    public ConnectionType ConnectionType { get; set; } = ConnectionType.TcpIp;

    // Ethernet
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 502;
    public int ConnectTimeoutMs { get; set; } = 1000;

    /// <summary>
    /// When true (default), TLS connections accept self-signed / incomplete chains
    /// typical of industrial Modbus/TCP Security devices.
    /// </summary>
    public bool AcceptInvalidCertificates { get; set; } = true;

    // Serial
    public string PortName { get; set; } = "COM1";
    public int BaudRate { get; set; } = 9600;
    public int DataBits { get; set; } = 8;
    public Parity Parity { get; set; } = Parity.None;
    public StopBits StopBits { get; set; } = StopBits.One;
    public Handshake Handshake { get; set; } = Handshake.None;
    public bool RtsEnable { get; set; }
    public bool DtrEnable { get; set; }

    public int ResponseTimeoutMs { get; set; } = 1000;
    public int DelayBetweenPollsMs { get; set; } = 20;

    public ConnectionSettings Clone() => new()
    {
        Id = Id,
        DisplayName = DisplayName,
        ConnectionType = ConnectionType,
        Host = Host,
        Port = Port,
        ConnectTimeoutMs = ConnectTimeoutMs,
        AcceptInvalidCertificates = AcceptInvalidCertificates,
        PortName = PortName,
        BaudRate = BaudRate,
        DataBits = DataBits,
        Parity = Parity,
        StopBits = StopBits,
        Handshake = Handshake,
        RtsEnable = RtsEnable,
        DtrEnable = DtrEnable,
        ResponseTimeoutMs = ResponseTimeoutMs,
        DelayBetweenPollsMs = DelayBetweenPollsMs
    };

    public string Summarize() => ConnectionType switch
    {
        ConnectionType.TcpIp => $"TCP {Host}:{Port}",
        ConnectionType.TcpIpSecure => $"TCP/TLS {Host}:{Port}",
        ConnectionType.UdpIp => $"UDP {Host}:{Port}",
        ConnectionType.RtuOverTcp => $"RTU/TCP {Host}:{Port}",
        ConnectionType.AsciiOverTcp => $"ASCII/TCP {Host}:{Port}",
        ConnectionType.RtuOverUdp => $"RTU/UDP {Host}:{Port}",
        ConnectionType.AsciiOverUdp => $"ASCII/UDP {Host}:{Port}",
        ConnectionType.SerialRtu => $"RTU {PortName}@{BaudRate} {FormatSerialMode()}",
        ConnectionType.SerialAscii => $"ASCII {PortName}@{BaudRate} {FormatSerialMode()}",
        _ => ConnectionType.ToString()
    };

    private string FormatSerialMode()
    {
        var parity = Parity switch
        {
            Parity.None => "N",
            Parity.Odd => "O",
            Parity.Even => "E",
            Parity.Mark => "M",
            Parity.Space => "S",
            _ => "?"
        };
        var stop = StopBits switch
        {
            StopBits.One => "1",
            StopBits.OnePointFive => "1.5",
            StopBits.Two => "2",
            _ => "?"
        };
        return $"{DataBits}{parity}{stop}";
    }
}
