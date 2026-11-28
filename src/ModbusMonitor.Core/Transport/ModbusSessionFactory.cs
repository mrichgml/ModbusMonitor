using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Models;

namespace ModbusMonitor.Core.Transport;

public sealed class ModbusSessionFactory : IModbusSessionFactory
{
    private readonly TrafficLog _traffic;

    public ModbusSessionFactory(TrafficLog traffic)
    {
        _traffic = traffic;
    }

    public IModbusSession Create(ConnectionSettings settings) => new NModbusSession(settings, _traffic);
}
