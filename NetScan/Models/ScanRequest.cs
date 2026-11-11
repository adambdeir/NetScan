namespace NetScan.Models;

/// <summary>
/// Defines one scan request submitted from the WinForms UI.
/// The object is intentionally simple so the native C/C++ bridge can translate it into unmanaged
/// parameters without carrying UI control state into the scanner layer.
/// </summary>
public sealed class ScanRequest
{
    #region Public Properties

    public string SubnetAddress { get; set; } = string.Empty;

    public int Cidr { get; set; }

    // When true, the scan targets the inclusive RangeStartIp..RangeEndIp instead of SubnetAddress/Cidr.
    // This enables arbitrary ranges that are not a single CIDR block (e.g. 172.16.1.0-172.16.11.255).
    public bool UseIpRange { get; set; }

    public string RangeStartIp { get; set; } = string.Empty;

    public string RangeEndIp { get; set; } = string.Empty;

    public string OutputFolder { get; set; } = string.Empty;

    public DateTime RequestedAt { get; set; }

    public bool IncludeIcmp { get; set; }

    public List<int> PortsToScan { get; set; } = new();

    #endregion

    #region Deep Probe Options

    // Deep Probe controls layered unauthenticated identity discovery. Each toggle maps to a native
    // option flag. Defaults are enabled because the goal of this phase is maximum authorized visibility.

    public bool UseDeepProbe { get; set; } = true;
    public bool UseReverseDns { get; set; } = true;
    public bool UseNetBios { get; set; } = true;
    public bool UseMdns { get; set; } = true;
    public bool UseLlmnR { get; set; } = true;
    public bool UseSnmp { get; set; } = true;
    public bool UseSsdp { get; set; } = true;
    public bool UseWsDiscovery { get; set; } = true;
    public bool UseHttpInspection { get; set; } = true;
    public bool UseTlsCertificateInspection { get; set; } = true;

    public int NameProbeTimeoutMs { get; set; } = 1000;
    public int SnmpTimeoutMs { get; set; } = 750;
    public int UdpDiscoveryTimeoutMs { get; set; } = 1000;
    public string SnmpCommunity { get; set; } = "public";

    #endregion

    #region Engine Options

    // Pacing and target-selection controls. Defaults keep a local /24 moving while capping bursts.
    public int MaxGlobalProbesPerSecond { get; set; } = 4000;
    public int MaxPer24ProbesPerSecond { get; set; } = 800;
    public int MaxInFlightHosts { get; set; } = 64;
    public int ConnectRetries { get; set; } = 1;
    public bool RandomizeOrder { get; set; } = true;
    public int RandomSeed { get; set; }
    public int ShardCount { get; set; } = 1;
    public int ShardIndex { get; set; }
    public bool UseSynScan { get; set; }
    public string AdditionalTargets { get; set; } = string.Empty;
    public string Exclusions { get; set; } = string.Empty;

    #endregion
}
