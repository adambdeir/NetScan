using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Derives reporting, confidence, and security-audit fields from the raw scanner result.
/// No network activity occurs here; this class only interprets data already collected by ARP, ICMP,
/// TCP, and Deep Probe so grid/export columns stay consistent.
/// </summary>
public static class DeviceFieldEnricher
{
    #region Constants

    private static readonly Dictionary<int, string> ServiceNames = new()
    {
        [21] = "FTP",
        [22] = "SSH",
        [23] = "Telnet",
        [25] = "SMTP",
        [53] = "DNS",
        [80] = "HTTP",
        [110] = "POP3",
        [135] = "RPC",
        [139] = "NetBIOS",
        [143] = "IMAP",
        [389] = "LDAP",
        [443] = "HTTPS",
        [445] = "SMB",
        [554] = "RTSP",
        [587] = "SMTP Submission",
        [993] = "IMAPS",
        [995] = "POP3S",
        [1433] = "SQL Server",
        [3306] = "MySQL",
        [3389] = "RDP",
        [5432] = "PostgreSQL",
        [5900] = "VNC",
        [3000] = "HTTP",
        [5000] = "HTTP",
        [5004] = "HTTP",
        [8000] = "HTTP",
        [8008] = "HTTP",
        [8080] = "HTTP Alt",
        [8081] = "HTTP",
        [8443] = "HTTPS Alt",
        [8888] = "HTTP",
        [9000] = "HTTP",
        [9090] = "HTTP",
        [9100] = "Printer RAW"
    };

    #endregion

    #region Public Methods

    /// <summary>
    /// Populates all derived fields on a scan result.
    /// The method catches and logs unexpected errors so derived reporting fields never break a scan.
    /// </summary>
    public static void Enrich(DeviceScanResult result)
    {
        try
        {
            UpdatePortSummaries(result);
            UpdateDetectionAndConfidence(result);
            UpdateRiskFields(result);
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to enrich derived fields for {result.IpAddress}.", ex);
        }
    }

    #endregion

    #region Port Summary Helpers

    /// <summary>
    /// Counts port states and creates compact summaries for grid and export columns.
    /// </summary>
    private static void UpdatePortSummaries(DeviceScanResult result)
    {
        List<string> openPorts = new();
        List<string> services = new();
        int closedCount = 0;
        int filteredCount = 0;

        foreach (KeyValuePair<int, string> portState in result.PortStates.OrderBy(item => item.Key))
        {
            string state = portState.Value ?? string.Empty;
            if (IsOpen(state))
            {
                string serviceName = GetServiceName(portState.Key);
                openPorts.Add($"{portState.Key}({serviceName})");
                services.Add(serviceName);
                continue;
            }

            if (IsClosed(state))
            {
                closedCount++;
                continue;
            }

            if (IsFiltered(state))
            {
                filteredCount++;
            }
        }

        result.OpenPortCount = openPorts.Count;
        result.ClosedPortCount = closedCount;
        result.FilteredPortCount = filteredCount;
        result.OpenPortsSummary = string.Join(";", openPorts);
        result.ServiceSummary = string.Join(";", services.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    #endregion

    #region Detection / Confidence Helpers

    /// <summary>
    /// Builds method and confidence values that explain why NetScan identified the device.
    /// Confidence is intentionally heuristic; it is supporting evidence, not proof.
    /// </summary>
    private static void UpdateDetectionAndConfidence(DeviceScanResult result)
    {
        var methods = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        if (IsOnlineText(result.ArpStatus) || !string.IsNullOrWhiteSpace(result.MacAddress))
        {
            methods.Add("ARP");
        }

        if (IsOnlineText(result.IcmpStatus) || result.IcmpRoundTripMs.HasValue || result.Ttl.HasValue)
        {
            methods.Add("ICMP");
        }

        foreach (int openPort in result.PortStates.Where(item => IsOpen(item.Value)).Select(item => item.Key).OrderBy(port => port))
        {
            methods.Add($"TCP{openPort}");
        }

        AddMethodWhenPresent(methods, "NetBIOS", result.NetBiosName);
        AddMethodWhenSource(methods, "mDNS", result.NameSource, "mDNS");
        AddMethodWhenSource(methods, "LLMNR", result.NameSource, "LLMNR");
        AddMethodWhenSource(methods, "HTTP", result.NameSource, "HTTP");
        AddMethodWhenSource(methods, "TLS", result.NameSource, "TLS");
        AddMethodWhenPresent(methods, "SNMP", result.SnmpSysName, result.SnmpSysDescr, result.SnmpSysObjectId);

        result.DetectionMethods = string.Join(";", methods);
        result.IdentityConfidence = CalculateIdentityConfidence(result);
        result.ManufacturerConfidence = CalculateManufacturerConfidence(result);
        result.DeviceTypeConfidence = CalculateDeviceTypeConfidence(result);
    }

    #endregion

    #region Risk Helpers

    /// <summary>
    /// Converts open services into a simple audit-oriented risk score and finding list.
    /// Scores are intentionally conservative and should be treated as triage hints.
    /// </summary>
    private static void UpdateRiskFields(DeviceScanResult result)
    {
        var findings = new List<string>();
        int score = 0;

        result.UsesInsecureHttp = result.PortStates.Any(item =>
            IsOpen(item.Value) &&
            (item.Key == 80 || item.Key == 8080 || item.Key == 8000 || item.Key == 8008 ||
             item.Key == 8081 || item.Key == 8888 || item.Key == 3000 || item.Key == 5000 ||
             item.Key == 5004 || item.Key == 9000 || item.Key == 9090));
        result.HasFtpOpen = IsPortOpen(result, 21);
        result.HasTelnetOpen = IsPortOpen(result, 23);
        result.HasRdpOpen = IsPortOpen(result, 3389);
        result.HasSmbOpen = IsPortOpen(result, 445);
        result.HasSnmpOpen = IsPortOpen(result, 161) || !string.IsNullOrWhiteSpace(result.SnmpSysDescr);
        result.HasUnknownOpenPorts = result.PortStates.Any(item => IsOpen(item.Value) && !ServiceNames.ContainsKey(item.Key));

        AddFinding(result.HasTelnetOpen, findings, ref score, 35, "Telnet is open");
        AddFinding(result.HasFtpOpen, findings, ref score, 25, "FTP is open");
        AddFinding(result.UsesInsecureHttp, findings, ref score, 15, "Insecure HTTP service is open");
        AddFinding(result.HasRdpOpen, findings, ref score, 20, "RDP is open");
        AddFinding(result.HasSmbOpen, findings, ref score, 15, "SMB is open");
        AddFinding(result.HasSnmpOpen, findings, ref score, 10, "SNMP responded");
        AddFinding(result.HasUnknownOpenPorts, findings, ref score, 10, "Unknown open ports detected");

        result.RiskScore = Math.Min(100, score);
        result.RiskLevel = result.RiskScore >= 60 ? "High" : result.RiskScore >= 25 ? "Medium" : "Low";
        result.SecurityFindings = string.Join("; ", findings);
    }

    #endregion

    #region Shared Helpers

    private static bool IsPortOpen(DeviceScanResult result, int port)
    {
        return result.PortStates.TryGetValue(port, out string? state) && IsOpen(state);
    }

    private static bool IsOpen(string? state)
    {
        return string.Equals(state, "Open", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsClosed(string? state)
    {
        return string.Equals(state, "Closed", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFiltered(string? state)
    {
        return string.Equals(state, "Filtered", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(state, "TimedOut", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsOnlineText(string? value)
    {
        return string.Equals(value, "Online", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetServiceName(int port)
    {
        return ServiceNames.TryGetValue(port, out string? serviceName) ? serviceName : "Unknown";
    }

    private static void AddMethodWhenPresent(SortedSet<string> methods, string method, params string[] values)
    {
        if (values.Any(value => !string.IsNullOrWhiteSpace(value)))
        {
            methods.Add(method);
        }
    }

    private static void AddMethodWhenSource(SortedSet<string> methods, string method, string source, string expectedFragment)
    {
        if (source.Contains(expectedFragment, StringComparison.OrdinalIgnoreCase))
        {
            methods.Add(method);
        }
    }

    private static string CalculateIdentityConfidence(DeviceScanResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.SnmpSysName) ||
            result.NameSource.Contains("SNMP", StringComparison.OrdinalIgnoreCase) ||
            result.NameSource.Contains("DNS", StringComparison.OrdinalIgnoreCase) ||
            result.NameSource.Contains("NetBIOS", StringComparison.OrdinalIgnoreCase))
        {
            return "High";
        }

        if (!string.IsNullOrWhiteSpace(result.ResolvedName) ||
            result.NameSource.Contains("mDNS", StringComparison.OrdinalIgnoreCase) ||
            result.NameSource.Contains("SSDP", StringComparison.OrdinalIgnoreCase) ||
            result.NameSource.Contains("HTTP", StringComparison.OrdinalIgnoreCase) ||
            result.NameSource.Contains("TLS", StringComparison.OrdinalIgnoreCase))
        {
            return "Medium";
        }

        return !string.IsNullOrWhiteSpace(result.MacAddress) ? "Low" : "Unknown";
    }

    private static string CalculateManufacturerConfidence(DeviceScanResult result)
    {
        if (result.ManufacturerSource.Contains("SNMP", StringComparison.OrdinalIgnoreCase) ||
            result.ManufacturerSource.Contains("SSDP", StringComparison.OrdinalIgnoreCase) ||
            result.ManufacturerSource.Contains("HTTP", StringComparison.OrdinalIgnoreCase))
        {
            return "High";
        }

        return result.ManufacturerSource.Contains("MAC", StringComparison.OrdinalIgnoreCase) ? "Medium" : "Unknown";
    }

    private static string CalculateDeviceTypeConfidence(DeviceScanResult result)
    {
        if (string.Equals(result.DeviceType, "Unknown", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(result.DeviceType))
        {
            return "Unknown";
        }

        return result.OpenPortCount > 0 || !string.IsNullOrWhiteSpace(result.SnmpSysDescr) ? "High" : "Medium";
    }

    private static void AddFinding(bool condition, List<string> findings, ref int score, int scoreToAdd, string finding)
    {
        if (!condition)
        {
            return;
        }

        findings.Add(finding);
        score += scoreToAdd;
    }

    #endregion
}
