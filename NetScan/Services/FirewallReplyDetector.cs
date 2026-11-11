using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Finds addresses that were marked Online only because a firewall or router answered TCP for them.
///
/// When NetScan scans a subnet the computer is not directly on, every probe goes through the gateway.
/// Firewalls such as WatchGuard can be set to reject blocked or unused addresses with a TCP reset, or
/// to answer every connection attempt as part of SYN-flood protection. Either way, every address
/// "answers" TCP, so every address looks Online, even when nothing is there.
///
/// Such replies share a fingerprint: no ARP, no ping, no name, no service details, and the exact same
/// open/closed pattern on every port across many addresses. A real host behind the same firewall
/// almost always differs in at least one port, or has a name, banner, or HTTP/SNMP details.
/// This runs once after a scan, because the pattern is only visible across the whole result set.
/// </summary>
public static class FirewallReplyDetector
{
    #region Constants

    public const string FirewallReplyStatus = "Firewall Reply";

    // At least this many addresses must share one port pattern before it is treated as a firewall.
    private const int MinimumMatchingAddresses = 8;

    // The shared pattern must also cover at least half of the TCP-only addresses, so a handful of
    // identical real servers in a mostly-real scan are not caught by mistake.
    private const double MinimumShareOfTcpOnlyAddresses = 0.5;

    #endregion

    #region Public Methods

    /// <summary>
    /// Re-labels firewall-generated replies as "Firewall Reply" and returns those results.
    /// Results with any independent evidence of a real device are never changed.
    /// </summary>
    public static List<DeviceScanResult> Apply(IReadOnlyCollection<DeviceScanResult> results)
    {
        var relabeled = new List<DeviceScanResult>();

        try
        {
            AppLogger.LogInfo($"Firewall reply detection started. Records={results.Count}");

            List<DeviceScanResult> tcpOnly = results.Where(IsTcpOnlyOnline).ToList();
            if (tcpOnly.Count < MinimumMatchingAddresses)
            {
                AppLogger.LogInfo($"Firewall reply detection finished. TCP-only online addresses={tcpOnly.Count}; too few to show a pattern.");
                return relabeled;
            }

            foreach (IGrouping<string, DeviceScanResult> group in tcpOnly.GroupBy(BuildPortFingerprint))
            {
                int count = group.Count();
                if (string.IsNullOrEmpty(group.Key) ||
                    count < MinimumMatchingAddresses ||
                    count < tcpOnly.Count * MinimumShareOfTcpOnlyAddresses)
                {
                    continue;
                }

                AppLogger.LogWarning($"Firewall reply pattern found: {count} of {tcpOnly.Count} TCP-only addresses share port pattern [{group.Key}] with no ARP, ping, name, or service details.");

                foreach (DeviceScanResult result in group)
                {
                    result.OnlineStatus = FirewallReplyStatus;
                    string note = $"Only TCP answered, with the same port pattern as {count - 1} other addresses and no ARP, ping, name, or service details. A firewall or router is most likely answering for an unused address.";
                    result.DiscoveryNotes = string.IsNullOrWhiteSpace(result.DiscoveryNotes) ? note : $"{result.DiscoveryNotes} | {note}";
                    relabeled.Add(result);
                }
            }

            AppLogger.LogInfo($"Firewall reply detection finished. Relabeled={relabeled.Count}");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Firewall reply detection failed. Results were left as the scanner reported them.", ex);
        }

        return relabeled;
    }

    /// <summary>
    /// True for a result the scanner reported as a Firewall Reply.
    /// </summary>
    public static bool IsFirewallReply(DeviceScanResult result)
    {
        return string.Equals(result.OnlineStatus, FirewallReplyStatus, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// True when the result is Online only through TCP and has no other sign of a real device.
    /// </summary>
    private static bool IsTcpOnlyOnline(DeviceScanResult result)
    {
        return string.Equals(result.OnlineStatus, "Online", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(result.IcmpStatus, "Online", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(result.ArpStatus, "Online", StringComparison.OrdinalIgnoreCase) &&
               string.IsNullOrWhiteSpace(result.MacAddress) &&
               string.IsNullOrWhiteSpace(result.ResolvedName) &&
               string.IsNullOrWhiteSpace(result.HostName) &&
               string.IsNullOrWhiteSpace(result.NetBiosName) &&
               string.IsNullOrWhiteSpace(result.SshBanner) &&
               string.IsNullOrWhiteSpace(result.HttpTitle) &&
               string.IsNullOrWhiteSpace(result.HttpServerHeader) &&
               string.IsNullOrWhiteSpace(result.SnmpSysName) &&
               string.IsNullOrWhiteSpace(result.SnmpSysDescr);
    }

    /// <summary>
    /// Builds a sorted "port=state" list of the ports that answered (Open or Closed).
    /// Timed-out and filtered ports are left out because they vary from probe to probe.
    /// </summary>
    private static string BuildPortFingerprint(DeviceScanResult result)
    {
        return string.Join(",", result.PortStates
            .Where(entry =>
                string.Equals(entry.Value, "Open", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.Value, "Closed", StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => entry.Key)
            .Select(entry => $"{entry.Key}={entry.Value}"));
    }

    #endregion
}
