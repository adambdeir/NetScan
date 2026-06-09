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
}
