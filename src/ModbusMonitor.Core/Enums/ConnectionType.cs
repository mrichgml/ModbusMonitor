namespace ModbusMonitor.Core.Enums;

/// <summary>
/// Supported Modbus transport connection types (aligned with Modbus Poll).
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
    AsciiOverUdp = 7
}
