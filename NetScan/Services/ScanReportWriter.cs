using System.Text;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Writes scan results to timestamped CSV files for audit handoff.
/// CSV writing is isolated from MainForm so report formatting can change later without touching UI code.
/// </summary>
public static class ScanReportWriter
{
    #region Constants

    private static readonly int[] ReportPorts = { 22, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389 };

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes all discovered devices to a timestamped NetScan CSV report and returns the full file path.
    /// </summary>
    public static string WriteCsvReport(string outputFolder, IReadOnlyCollection<DeviceScanResult> results)
    {
        try
        {
            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(outputFolder);
            if (!directoryResult.IsValid)
            {
                throw new InvalidOperationException(directoryResult.Message);
            }

            string fileName = $"NetScan_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string reportPath = Path.Combine(outputFolder, fileName);

            var builder = new StringBuilder();
            builder.AppendLine(
                "IPAddress,OnlineStatus,ArpStatus,IcmpStatus,MacAddress,Manufacturer,ManufacturerSource," +
                "ResolvedName,NameSource,HostName,NetBIOSName,DeviceType,Vendor,Model,FirmwareOrOs," +
                "Port22,Port25,Port53,Port80,Port135,Port139,Port443,Port445,Port554,Port8080,Port3389," +
                "LastResponseTime,DiscoveryNotes,Notes");

            foreach (DeviceScanResult result in results)
            {
                builder.AppendLine(BuildCsvLine(result));
            }

            File.WriteAllText(reportPath, builder.ToString(), Encoding.UTF8);
            AppLogger.LogInfo($"CSV report written. Path={reportPath}, Records={results.Count}");

            return reportPath;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to write scan report.", ex);
            throw;
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Builds one escaped CSV row for a device result.
    /// </summary>
    private static string BuildCsvLine(DeviceScanResult result)
    {
        var fields = new List<string>
        {
            result.IpAddress,
            result.OnlineStatus,
            result.ArpStatus,
            result.IcmpStatus,
            result.MacAddress,
            result.Manufacturer,
            result.ManufacturerSource,
            result.ResolvedName,
            result.NameSource,
            result.HostName,
            result.NetBiosName,
            result.DeviceType,
            result.Vendor,
            result.Model,
            result.FirmwareOrOs
        };

        foreach (int port in ReportPorts)
        {
            fields.Add(result.PortStates.TryGetValue(port, out string? state) ? state : "Not Checked");
        }

        fields.Add(result.LastResponseTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty);
        fields.Add(result.DiscoveryNotes);
        fields.Add(result.Notes);

        return string.Join(",", fields.Select(EscapeCsvField));
    }

    /// <summary>
    /// Escapes a CSV value according to standard quote escaping rules.
    /// </summary>
    private static string EscapeCsvField(string? value)
    {
        string safeValue = value ?? string.Empty;
        bool mustQuote = safeValue.Contains(',') || safeValue.Contains('"') || safeValue.Contains('\r') || safeValue.Contains('\n');

        if (safeValue.Contains('"'))
        {
            safeValue = safeValue.Replace("\"", "\"\"");
        }

        return mustQuote ? $"\"{safeValue}\"" : safeValue;
    }

    #endregion
}
