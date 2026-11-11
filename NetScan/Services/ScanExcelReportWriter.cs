using ClosedXML.Excel;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Writes scan results to a real .xlsx workbook using the managed ClosedXML library.
///
/// Per project rules this uses NO COM / Excel automation. ClosedXML builds the Office Open XML file
/// directly in managed code, so no Excel installation or interop is required on the machine.
/// Columns match ScanReportWriter (CSV) so the Excel and CSV exports stay in sync.
/// </summary>
public static class ScanExcelReportWriter
{
    #region Constants

    private static readonly int[] ReportPorts = { 22, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389 };

    private static readonly string[] Headers =
    {
        "IP Address",
        "Online Status",
        "ARP Status",
        "ICMP Status",
        "MAC Address",
        "Manufacturer",
        "Manufacturer Source",
        "Resolved Name",
        "Name Source",
        "Host Name",
        "NetBIOS Name",
        "Device Type",
        "Vendor",
        "Model",
        "Firmware / OS",
        "Port 22 SSH",
        "Port 25 SMTP",
        "Port 53 DNS",
        "Port 80 HTTP",
        "Port 135 RPC",
        "Port 139 NetBIOS",
        "Port 443 HTTPS",
        "Port 445 SMB",
        "Port 554 RTSP",
        "Port 8080 HTTP Alt",
        "Port 3389 RDP",
        "Last Response Time",
        "Discovery Notes",
        "Notes",
        "Scan ID",
        "Scan Started At",
        "Scanner Host Name",
        "Scanner IP Address",
        "Subnet CIDR",
        "Probe Profile",
        "ICMP RTT ms",
        "TTL",
        "Open Port Count",
        "Closed Port Count",
        "Filtered Port Count",
        "Open Ports Summary",
        "Service Summary",
        "Detection Methods",
        "Identity Confidence",
        "Manufacturer Confidence",
        "Device Type Confidence",
        "HTTP Title",
        "HTTP Server Header",
        "SSH Banner",
        "SNMP sysName",
        "SNMP sysDescr",
        "SNMP sysObjectId",
        "Risk Level",
        "Risk Score",
        "Security Findings",
        "Uses Insecure HTTP",
        "Has RDP Open",
        "Has SMB Open",
        "Has Telnet Open",
        "Has FTP Open",
        "Has SNMP Open",
        "Has Unknown Open Ports",
        "First Seen",
        "Last Seen",
        "Seen Count",
        "Is New Device",
        "Was Online Last Scan",
        "Status Changed"
    };

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes all discovered devices to the given .xlsx file path and returns that path.
    /// The output folder is ensured first so a freshly chosen location is created if needed.
    /// </summary>
    public static string WriteExcelReport(string outputFolder, string filePath, IReadOnlyCollection<DeviceScanResult> results)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A target Excel file path is required.", nameof(filePath));
            }

            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(outputFolder);
            if (!directoryResult.IsValid)
            {
                throw new InvalidOperationException(directoryResult.Message);
            }

            string reportPath = filePath;

            // ClosedXML resources are disposable; a using block guarantees the file handle is released.
            using var workbook = new XLWorkbook();
            IXLWorksheet worksheet = workbook.AddWorksheet("NetScan Results");

            WriteHeaderRow(worksheet);
            WriteDataRows(worksheet, results);
            FinalizeWorksheet(worksheet);

            workbook.SaveAs(reportPath);
            AppLogger.LogInfo($"Excel report written. Path={reportPath}, Records={results.Count}");

            return reportPath;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to write Excel report.", ex);
            throw;
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Writes and styles the bold header row.
    /// </summary>
    private static void WriteHeaderRow(IXLWorksheet worksheet)
    {
        for (int column = 0; column < Headers.Length; column++)
        {
            IXLCell cell = worksheet.Cell(1, column + 1);
            cell.Value = Headers[column];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Alignment.WrapText = false;
        }
    }

    /// <summary>
    /// Writes one worksheet row per device result, matching the CSV column order.
    /// </summary>
    private static void WriteDataRows(IXLWorksheet worksheet, IReadOnlyCollection<DeviceScanResult> results)
    {
        int row = 2;

        foreach (DeviceScanResult result in results)
        {
            int column = 1;

            worksheet.Cell(row, column++).Value = result.IpAddress;
            worksheet.Cell(row, column++).Value = result.OnlineStatus;
            worksheet.Cell(row, column++).Value = result.ArpStatus;
            worksheet.Cell(row, column++).Value = result.IcmpStatus;
            worksheet.Cell(row, column++).Value = result.MacAddress;
            worksheet.Cell(row, column++).Value = result.Manufacturer;
            worksheet.Cell(row, column++).Value = result.ManufacturerSource;
            worksheet.Cell(row, column++).Value = result.ResolvedName;
            worksheet.Cell(row, column++).Value = result.NameSource;
            worksheet.Cell(row, column++).Value = result.HostName;
            worksheet.Cell(row, column++).Value = result.NetBiosName;
            worksheet.Cell(row, column++).Value = result.DeviceType;
            worksheet.Cell(row, column++).Value = result.Vendor;
            worksheet.Cell(row, column++).Value = result.Model;
            worksheet.Cell(row, column++).Value = result.FirmwareOrOs;

            foreach (int port in ReportPorts)
            {
                worksheet.Cell(row, column++).Value =
                    result.PortStates.TryGetValue(port, out string? state) ? state : "Not Checked";
            }

            worksheet.Cell(row, column++).Value = result.LastResponseTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.DiscoveryNotes;
            worksheet.Cell(row, column++).Value = result.Notes;
            worksheet.Cell(row, column++).Value = result.ScanId;
            worksheet.Cell(row, column++).Value = result.ScanStartedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.ScannerHostName;
            worksheet.Cell(row, column++).Value = result.ScannerIPAddress;
            worksheet.Cell(row, column++).Value = result.SubnetCIDR;
            worksheet.Cell(row, column++).Value = result.ProbeProfile;
            worksheet.Cell(row, column++).Value = result.IcmpRoundTripMs?.ToString() ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.Ttl?.ToString() ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.OpenPortCount;
            worksheet.Cell(row, column++).Value = result.ClosedPortCount;
            worksheet.Cell(row, column++).Value = result.FilteredPortCount;
            worksheet.Cell(row, column++).Value = result.OpenPortsSummary;
            worksheet.Cell(row, column++).Value = result.ServiceSummary;
            worksheet.Cell(row, column++).Value = result.DetectionMethods;
            worksheet.Cell(row, column++).Value = result.IdentityConfidence;
            worksheet.Cell(row, column++).Value = result.ManufacturerConfidence;
            worksheet.Cell(row, column++).Value = result.DeviceTypeConfidence;
            worksheet.Cell(row, column++).Value = result.HttpTitle;
            worksheet.Cell(row, column++).Value = result.HttpServerHeader;
            worksheet.Cell(row, column++).Value = result.SshBanner;
            worksheet.Cell(row, column++).Value = result.SnmpSysName;
            worksheet.Cell(row, column++).Value = result.SnmpSysDescr;
            worksheet.Cell(row, column++).Value = result.SnmpSysObjectId;
            worksheet.Cell(row, column++).Value = result.RiskLevel;
            worksheet.Cell(row, column++).Value = result.RiskScore;
            worksheet.Cell(row, column++).Value = result.SecurityFindings;
            worksheet.Cell(row, column++).Value = result.UsesInsecureHttp;
            worksheet.Cell(row, column++).Value = result.HasRdpOpen;
            worksheet.Cell(row, column++).Value = result.HasSmbOpen;
            worksheet.Cell(row, column++).Value = result.HasTelnetOpen;
            worksheet.Cell(row, column++).Value = result.HasFtpOpen;
            worksheet.Cell(row, column++).Value = result.HasSnmpOpen;
            worksheet.Cell(row, column++).Value = result.HasUnknownOpenPorts;
            worksheet.Cell(row, column++).Value = result.FirstSeen?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.LastSeen?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
            worksheet.Cell(row, column++).Value = result.SeenCount;
            worksheet.Cell(row, column++).Value = result.IsNewDevice;
            worksheet.Cell(row, column++).Value = result.WasOnlineLastScan;
            worksheet.Cell(row, column++).Value = result.StatusChanged;

            row++;
        }
    }

    /// <summary>
    /// Applies an auto filter, frozen header row, and sensible column widths.
    /// </summary>
    private static void FinalizeWorksheet(IXLWorksheet worksheet)
    {
        worksheet.SheetView.FreezeRows(1);
        worksheet.RangeUsed()?.SetAutoFilter();

        worksheet.Columns().AdjustToContents();

        // Cap very wide columns (notes can be long) so the sheet stays readable.
        foreach (IXLColumn column in worksheet.ColumnsUsed())
        {
            if (column.Width > 60)
            {
                column.Width = 60;
            }
        }
    }

    #endregion
}
