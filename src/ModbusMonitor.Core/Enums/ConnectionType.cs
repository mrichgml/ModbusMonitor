namespace ModbusMonitor.Core.Enums;

/// <summary>
/// Supported Modbus transport connection types.
/// </summary>
public enum ConnectionType
{
    SerialRtu = 0,
    SerialAscii = 1,
    TcpIp = 2,
    UdpIp = 3,
    RtuOverTcp = 4,
    AsciiOverTcp = 5,
    RtuOverUdp = 6,
    AsciiOverUdp = 7,
    /// <summary>Modbus/TCP Security (TLS), typically port 802.</summary>
    TcpIpSecure = 8
}
