namespace ModbusMonitor.Licensing;

/// <summary>
/// Paywall hook. Trial builds enforce a limited continuous runtime;
/// activating a license key removes the limit.
/// </summary>
public interface ILicenseService
{
    LicenseStatus Current { get; }

    event EventHandler? StatusChanged;

    void StartSession();

    void Tick();

    bool TryActivate(string licenseKey, out string message);

    void Deactivate();
}
