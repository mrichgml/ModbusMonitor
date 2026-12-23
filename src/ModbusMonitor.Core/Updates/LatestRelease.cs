namespace ModbusMonitor.Core.Updates;

/// <summary>A published release the app can point the operator at.</summary>
public sealed record LatestRelease(AppVersion Version, string Tag, Uri PageUrl, Uri LinkUrl, string LinkLabel);
