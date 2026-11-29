namespace ModbusMonitor.Simulator.Core;

/// <summary>
/// Detects listen-endpoint collisions between simulator slave instances
/// (TCP/UDP bind address+port, serial port name).
/// </summary>
public static class SimulatorBindConflict
{
    /// <summary>
    /// Returns a reason if <paramref name="candidate"/> would collide with
    /// <paramref name="occupied"/>, otherwise <c>null</c>.
    /// </summary>
    public static string? Describe(SimulatorConfig candidate, SimulatorConfig occupied)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(occupied);

        if (candidate.Transport == SimulatorTransport.SerialRtu ||
            occupied.Transport == SimulatorTransport.SerialRtu)
        {
            if (candidate.Transport != SimulatorTransport.SerialRtu ||
                occupied.Transport != SimulatorTransport.SerialRtu)
            {
                return null;
            }

            if (SameSerial(candidate.SerialPortName, occupied.SerialPortName))
            {
                return $"serial port {NormalizeSerial(candidate.SerialPortName)} is already in use";
            }

            return null;
        }

        var portA = candidate.Port;
        var portB = occupied.Port;
        if (portA <= 0 || portB <= 0 || portA != portB)
        {
            return null;
        }

        if (!ListenAddressesOverlap(candidate.ListenAddress, occupied.ListenAddress))
        {
            return null;
        }

        if (candidate.Transport != occupied.Transport)
        {
            return $"{candidate.Transport} port {portA} overlaps {occupied.Transport} {FormatEndpoint(occupied)}";
        }

        return $"{candidate.Transport} {FormatEndpoint(occupied)} is already bound";
    }

    public static string? DescribeAgainst(
        SimulatorConfig candidate,
        IEnumerable<SimulatorConfig> occupied)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(occupied);

        foreach (var other in occupied)
        {
            var reason = Describe(candidate, other);
            if (reason is not null)
            {
                return reason;
            }
        }

        return null;
    }

    public static bool ListenAddressesOverlap(string? left, string? right)
    {
        var a = NormalizeAddress(left);
        var b = NormalizeAddress(right);
        if (a == b)
        {
            return true;
        }

        if (IsWildcard(a) || IsWildcard(b))
        {
            return true;
        }

        return IsLoopback(a) && IsLoopback(b);
    }

    /// <summary>Next free TCP/UDP port at or above <paramref name="preferred"/>.</summary>
    public static int SuggestListenPort(int preferred, IEnumerable<int> usedPorts)
    {
        var used = usedPorts.Where(p => p > 0).ToHashSet();
        var port = preferred <= 0 ? 502 : preferred;
        while (used.Contains(port) && port < 65535)
        {
            port++;
        }

        return port;
    }

    public static string FormatEndpoint(SimulatorConfig config)
    {
        if (config.Transport == SimulatorTransport.SerialRtu)
        {
            return NormalizeSerial(config.SerialPortName);
        }

        return $"{NormalizeAddress(config.ListenAddress)}:{config.Port}";
    }

    internal static string NormalizeAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return "0.0.0.0";
        }

        return address.Trim().Trim('[', ']').ToLowerInvariant();
    }

    internal static bool IsWildcard(string normalized) =>
        normalized is "0.0.0.0" or "::" or "*" or "any";

    internal static bool IsLoopback(string normalized) =>
        normalized is "127.0.0.1" or "::1" or "localhost";

    private static bool SameSerial(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left) &&
        !string.IsNullOrWhiteSpace(right) &&
        string.Equals(NormalizeSerial(left), NormalizeSerial(right), StringComparison.Ordinal);

    private static string NormalizeSerial(string? name) =>
        string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim().ToUpperInvariant();
}
