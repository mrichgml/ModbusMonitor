namespace ModbusMonitor.Licensing;

public enum LicenseKind
{
    Trial,
    Licensed,
    Expired
}

public sealed class LicenseStatus
{
    public LicenseKind Kind { get; init; } = LicenseKind.Trial;

    public TimeSpan RemainingRuntime { get; init; }

    public TimeSpan TrialLimit { get; init; }

    public string? LicenseKeyMasked { get; init; }

    public string Message { get; init; } = string.Empty;

    public bool CanUseApp => Kind is LicenseKind.Trial or LicenseKind.Licensed;
}
