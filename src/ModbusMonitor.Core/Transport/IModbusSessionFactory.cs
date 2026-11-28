using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Transport;

public interface IModbusSessionFactory
{
    IModbusSession Create(ConnectionSettings settings);
}
