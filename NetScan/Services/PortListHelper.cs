namespace NetScan.Services;

/// <summary>
/// Builds the TCP port list for a scan. Built-in ports cover common management services. Extra
/// ports come from ExtraTcpPorts in the INI so an operator can add appliance UIs (5004, 9000, ...)
/// without a rebuild. The native asset struct stores at most 24 ports.
/// </summary>
public static class PortListHelper
{
    #region Constants

    public const string ExtraTcpPortsKey = "ExtraTcpPorts";
    public const string DefaultExtraTcpPorts = "3000,5000,5004,8000,8008,8081,8888,9000,9090";
    public const int MaxStoredPorts = 24;

    private static readonly int[] BuiltInPorts =
    {
        21, 22, 23, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389, 8443
    };

    #endregion

    #region Public Methods

    /// <summary>
    /// Returns the unique, ordered port list for this scan, capped at the native storage limit.
    /// </summary>
    public static List<int> GetPortsToScan()
    {
        var ports = new List<int>();
        foreach (int port in BuiltInPorts)
        {
            AddPort(ports, port);
        }

        foreach (int port in ParsePortList(IniFile.ReadString(ExtraTcpPortsKey, DefaultExtraTcpPorts)))
        {
            AddPort(ports, port);
        }

        if (ports.Count > MaxStoredPorts)
        {
            AppLogger.LogWarning($"TCP port list truncated from {ports.Count} to {MaxStoredPorts} because the native scanner stores that many results.");
            ports = ports.Take(MaxStoredPorts).ToList();
        }

        AppLogger.LogInfo($"TCP port list: {string.Join(",", ports)}");
        return ports;
    }

    /// <summary>
    /// Writes ExtraTcpPorts into a new INI so operators can see and edit the list.
    /// </summary>
    public static void EnsureIniKey()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(IniFile.ReadString(ExtraTcpPortsKey, string.Empty)))
            {
                IniFile.WriteString(ExtraTcpPortsKey, DefaultExtraTcpPorts);
                AppLogger.LogInfo($"Wrote default {ExtraTcpPortsKey} to INI: {DefaultExtraTcpPorts}");
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to ensure ExtraTcpPorts in the INI.", ex);
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Splits a comma/space/semicolon list of port numbers and keeps values in 1..65535.
    /// </summary>
    private static IEnumerable<int> ParsePortList(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            yield break;
        }

        foreach (string token in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(token.Trim(), out int port) && port >= 1 && port <= 65535)
            {
                yield return port;
            }
        }
    }

    /// <summary>
    /// Adds a port once, in first-seen order.
    /// </summary>
    private static void AddPort(List<int> ports, int port)
    {
        if (!ports.Contains(port))
        {
            ports.Add(port);
        }
    }

    #endregion
}
