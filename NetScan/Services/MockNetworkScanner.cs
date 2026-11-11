using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Temporary scanner used for phase-one UI development.
/// It simulates ICMP checks and port state discovery so the WinForms workflow, grid display,
/// cancellation, progress messages, and report writer can be tested before the C/C++ scanner exists.
/// </summary>
public sealed class MockNetworkScanner : INetworkScanner
{
    #region Constants

    private static readonly string[] SampleStates = { "Open", "Closed", "Filtered", "Not Checked" };

    #endregion

    #region Public Methods

    /// <summary>
    /// Simulates a subnet scan by emitting progress messages and realistic sample device results.
    /// </summary>
    public async Task ScanAsync(ScanRequest request, IProgress<ScanProgressUpdate> progress, CancellationToken cancellationToken)
    {
        try
        {
            AppLogger.LogInfo($"Mock scan started. Subnet={request.SubnetAddress}, CIDR={request.Cidr}");

            List<DeviceScanResult> sampleResults = BuildSampleResults(request);
            int totalSteps = sampleResults.Count + 2;
            int currentStep = 0;

            progress.Report(new ScanProgressUpdate
            {
                PercentComplete = CalculatePercent(++currentStep, totalSteps),
                Message = $"Starting ICMP/ping discovery for {request.SubnetAddress}/{request.Cidr}."
            });

            await Task.Delay(400, cancellationToken);

            foreach (DeviceScanResult device in sampleResults)
            {
                cancellationToken.ThrowIfCancellationRequested();

                progress.Report(new ScanProgressUpdate
                {
                    PercentComplete = CalculatePercent(currentStep, totalSteps),
                    Message = $"ICMP/ping check completed for {device.IpAddress}: {device.IcmpStatus}."
                });

                await Task.Delay(250, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                progress.Report(new ScanProgressUpdate
                {
                    PercentComplete = CalculatePercent(++currentStep, totalSteps),
                    Message = $"Port audit completed for {device.IpAddress}.",
                    DeviceResult = device
                });

                AppLogger.LogInfo($"Mock device result emitted. IP={device.IpAddress}, ICMP={device.IcmpStatus}");
                await Task.Delay(250, cancellationToken);
            }

            progress.Report(new ScanProgressUpdate
            {
                PercentComplete = 100,
                Message = "Mock scan completed successfully.",
                IsCompleted = true
            });

            AppLogger.LogInfo("Mock scan completed.");
        }
        catch (OperationCanceledException)
        {
            AppLogger.LogWarning("Mock scan cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Mock scan failed.", ex);
            progress.Report(new ScanProgressUpdate
            {
                PercentComplete = 0,
                Message = "Mock scan failed.",
                HasError = true,
                ErrorMessage = "The mock scanner encountered an error."
            });
            throw;
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Builds deterministic sample results so UI testing is repeatable.
    /// </summary>
    private static List<DeviceScanResult> BuildSampleResults(ScanRequest request)
    {
        var results = new List<DeviceScanResult>();
        string subnetPrefix = GetSubnetPrefix(request.SubnetAddress);

        results.Add(CreateDevice($"{subnetPrefix}.1", "Online", "00-14-22-01-44-01", "gateway", "GATEWAY", "Network Device", request.PortsToScan, 0));
        results.Add(CreateDevice($"{subnetPrefix}.10", "Online", "00-25-96-FF-12-10", "fileserver", "FILESERVER", "Windows Computer / Server", request.PortsToScan, 1));
        results.Add(CreateDevice($"{subnetPrefix}.25", "No Reply", "", "", "", "Unknown", request.PortsToScan, 2));
        results.Add(CreateDevice($"{subnetPrefix}.42", "Online", "AC-DE-48-00-11-42", "workstation-42", "WS42", "Windows Computer / Server", request.PortsToScan, 3));

        return results;
    }

    /// <summary>
    /// Creates one sample device and assigns repeatable port states.
    /// </summary>
    private static DeviceScanResult CreateDevice(
        string ipAddress,
        string icmpStatus,
        string macAddress,
        string hostName,
        string netBiosName,
        string deviceType,
        IReadOnlyList<int> ports,
        int stateOffset)
    {
        var portStates = new Dictionary<int, string>();

        for (int index = 0; index < ports.Count; index++)
        {
            portStates[ports[index]] = SampleStates[(index + stateOffset) % SampleStates.Length];
        }

        bool online = icmpStatus.Equals("Online", StringComparison.OrdinalIgnoreCase);
        bool hasMac = !string.IsNullOrWhiteSpace(macAddress);

        return new DeviceScanResult
        {
            IpAddress = ipAddress,
            OnlineStatus = online ? "Online" : "No Response",
            ArpStatus = hasMac ? "Online" : "No Response",
            IcmpStatus = icmpStatus,
            MacAddress = macAddress,
            Manufacturer = hasMac ? "Mock Manufacturer" : "Unknown Manufacturer",
            ManufacturerSource = hasMac ? "MAC OUI" : string.Empty,
            Vendor = hasMac ? "Mock Manufacturer" : "Unknown Vendor",
            Model = string.Empty,
            FirmwareOrOs = string.Empty,
            ResolvedName = hostName,
            NameSource = string.IsNullOrWhiteSpace(hostName) ? string.Empty : "Mock",
            HostName = hostName,
            NetBiosName = netBiosName,
            DeviceType = deviceType,
            PortStates = portStates,
            LastResponseTime = online ? DateTime.Now : null,
            IcmpRoundTripMs = online ? 4 + stateOffset : null,
            Ttl = online ? (stateOffset % 2 == 0 ? 64 : 128) : null,
            HttpTitle = online && portStates.TryGetValue(80, out string? httpState) && httpState == "Open"
                ? "Mock Device Web Console"
                : string.Empty,
            HttpServerHeader = online && portStates.TryGetValue(80, out string? serverState) && serverState == "Open"
                ? "MockHttp/1.0"
                : string.Empty,
            SshBanner = online && portStates.TryGetValue(22, out string? sshState) && sshState == "Open"
                ? "SSH-2.0-OpenSSH_Mock"
                : string.Empty,
            SnmpSysName = online && deviceType.Contains("Network", StringComparison.OrdinalIgnoreCase)
                ? hostName
                : string.Empty,
            SnmpSysDescr = online && deviceType.Contains("Network", StringComparison.OrdinalIgnoreCase)
                ? "Mock SNMP system description for UI validation."
                : string.Empty,
            SnmpSysObjectId = online && deviceType.Contains("Network", StringComparison.OrdinalIgnoreCase)
                ? "1.3.6.1.4.1.8072.3.2.10"
                : string.Empty,
            DiscoveryNotes = online ? "Mock Deep Probe identity for UI validation." : string.Empty,
            Notes = online
                ? "Mock result for UI validation."
                : "ICMP did not respond; ports may be filtered."
        };
    }

    /// <summary>
    /// Converts a network address like 192.168.0.0 into the first three octets used for mock hosts.
    /// </summary>
    private static string GetSubnetPrefix(string subnetAddress)
    {
        string[] parts = subnetAddress.Split('.');
        if (parts.Length < 3)
        {
            return "192.168.0";
        }

        return $"{parts[0]}.{parts[1]}.{parts[2]}";
    }

    /// <summary>
    /// Calculates bounded progress percentages for display in the progress bar.
    /// </summary>
    private static int CalculatePercent(int completedSteps, int totalSteps)
    {
        if (totalSteps <= 0)
        {
            return 0;
        }

        return Math.Max(0, Math.Min(100, completedSteps * 100 / totalSteps));
    }

    #endregion
}
