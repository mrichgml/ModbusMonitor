using ModbusMonitor.Core.Logging;
using ModbusMonitor.Core.Transport;
using ModbusMonitor.Core.Workspace;
using ModbusMonitor.Licensing;

namespace ModbusMonitor.App.Services;

/// <summary>
/// Lightweight composition root shared by the desktop app.
/// </summary>
public sealed class AppServices
{
    public AppServices()
    {
        Traffic = new TrafficLog();
        SessionFactory = new ModbusSessionFactory(Traffic);
        Workspace = new WorkspaceService();
        License = new TrialLicenseService();
        License.StartSession();
    }

    public TrafficLog Traffic { get; }

    public IModbusSessionFactory SessionFactory { get; }

    public WorkspaceService Workspace { get; }

    public ILicenseService License { get; }
}
