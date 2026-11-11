namespace NetScan.Models;

/// <summary>
/// Represents one discovered network device and the high-value fields displayed in the results grid.
/// Phase three (Deep Probe) enriches each online device with layered identity data gathered from
/// unauthenticated discovery protocols (Reverse DNS, NetBIOS, mDNS, LLMNR, SNMP, SSDP, WS-Discovery,
/// HTTP, and TLS). ICMP/ARP status are first-class properties because reachability is a key audit
/// signal and should not be hidden inside notes or port metadata.
/// </summary>
public sealed class DeviceScanResult
{
    #region Public Properties

    public string IpAddress { get; set; } = string.Empty;

    public string IcmpStatus { get; set; } = "Not Checked";

    public string MacAddress { get; set; } = string.Empty;

    public string Manufacturer { get; set; } = string.Empty;

    public string HostName { get; set; } = string.Empty;

    public string NetBiosName { get; set; } = string.Empty;

    public string DeviceType { get; set; } = string.Empty;

    public Dictionary<int, string> PortStates { get; set; } = new();

    public DateTime? LastResponseTime { get; set; }

    public string Notes { get; set; } = string.Empty;

    #endregion

    #region Scan Tracking Fields

    public string ScanId { get; set; } = string.Empty;

    public DateTime? ScanStartedAt { get; set; }

    public string ScannerHostName { get; set; } = string.Empty;

    public string ScannerIPAddress { get; set; } = string.Empty;

    public string SubnetCIDR { get; set; } = string.Empty;

    public string ProbeProfile { get; set; } = string.Empty;

    #endregion

    #region Identity / Discovery Fields

    // Deep Probe enrichment. These fields are populated by the native scanner and then refined by the
    // managed DeviceNameResolver fallback. Never overwrite a strong value with a weaker/blank value.

    public string OnlineStatus { get; set; } = "Unknown";

    public string ArpStatus { get; set; } = "Unknown";

    public string ManufacturerSource { get; set; } = string.Empty;

    public string Vendor { get; set; } = "Unknown Vendor";

    public string Model { get; set; } = string.Empty;

    public string FirmwareOrOs { get; set; } = string.Empty;

    public string ResolvedName { get; set; } = string.Empty;

    public string NameSource { get; set; } = string.Empty;

    public string DiscoveryNotes { get; set; } = string.Empty;

    #endregion

    #region Confidence / Behavior Fields

    public string DetectionMethods { get; set; } = string.Empty;

    public string IdentityConfidence { get; set; } = string.Empty;

    public string ManufacturerConfidence { get; set; } = string.Empty;

    public string DeviceTypeConfidence { get; set; } = string.Empty;

    public int? IcmpRoundTripMs { get; set; }

    public int? Ttl { get; set; }

    public int OpenPortCount { get; set; }

    public int ClosedPortCount { get; set; }

    public int FilteredPortCount { get; set; }

    public string OpenPortsSummary { get; set; } = string.Empty;

    public string ServiceSummary { get; set; } = string.Empty;

    #endregion

    #region Protocol Detail Fields

    public string HttpTitle { get; set; } = string.Empty;

    public string HttpServerHeader { get; set; } = string.Empty;

    public string SshBanner { get; set; } = string.Empty;

    public string SnmpSysName { get; set; } = string.Empty;

    public string SnmpSysDescr { get; set; } = string.Empty;

    public string SnmpSysObjectId { get; set; } = string.Empty;

    #endregion

    #region Security / Audit Fields

    public string RiskLevel { get; set; } = "Low";

    public int RiskScore { get; set; }

    public string SecurityFindings { get; set; } = string.Empty;

    public bool UsesInsecureHttp { get; set; }

    public bool HasRdpOpen { get; set; }

    public bool HasSmbOpen { get; set; }

    public bool HasTelnetOpen { get; set; }

    public bool HasFtpOpen { get; set; }

    public bool HasSnmpOpen { get; set; }

    public bool HasUnknownOpenPorts { get; set; }

    #endregion

    #region Asset History Fields

    public DateTime? FirstSeen { get; set; }

    public DateTime? LastSeen { get; set; }

    public int SeenCount { get; set; }

    public bool IsNewDevice { get; set; }

    public bool WasOnlineLastScan { get; set; }

    public string StatusChanged { get; set; } = string.Empty;

    #endregion
}
