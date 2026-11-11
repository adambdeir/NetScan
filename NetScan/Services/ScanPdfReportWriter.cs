using System.Globalization;
using System.Text;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Writes scan results to a landscape PDF table that can be printed or handed to someone without NetScan.
/// The PDF holds the columns a reader needs at a glance; the Excel export keeps every column.
/// Built with PdfDocumentBuilder, so no PDF library or COM component is involved.
/// </summary>
public static class ScanPdfReportWriter
{
    private const int PageWidth = 792;
    private const int PageHeight = 612;
    private const int Margin = 36;
    private const int FontSize = 7;
    private const int RowHeight = 12;

    /// <summary>
    /// Helvetica averages about half the font size per character, so a column of a given width
    /// holds roughly width / (FontSize * 0.5) characters before text would run into the next column.
    /// </summary>
    private const double AverageCharacterWidth = FontSize * 0.52;

    private static readonly ReportColumn[] Columns =
    {
        new("IP Address", 66, result => result.IpAddress),
        new("Status", 44, result => result.OnlineStatus),
        new("MAC Address", 78, result => result.MacAddress),
        new("Manufacturer", 100, result => result.Manufacturer),
        new("Name", 112, result => FirstNonEmpty(result.ResolvedName, result.HostName, result.NetBiosName)),
        new("Device Type", 80, result => result.DeviceType),
        new("Open Ports", 150, result => result.OpenPortsSummary),
        new("Risk", 42, result => result.RiskLevel),
        new("Last Seen", 48, result => result.LastResponseTime?.ToString("HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty)
    };

    /// <summary>
    /// Creates the PDF at filePath for the given results and returns the path.
    /// Rows are sorted by IP address so the printout reads in network order.
    /// </summary>
    public static string WritePdfReport(string filePath, IReadOnlyCollection<DeviceScanResult> results, string scopeDescription)
    {
        try
        {
            string? folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                Directory.CreateDirectory(folder);
            }

            List<DeviceScanResult> rows = results.OrderBy(result => IpSortKey(result.IpAddress)).ToList();
            List<string> pages = BuildPages(rows, scopeDescription);
            File.WriteAllBytes(filePath, PdfDocumentBuilder.Build(pages, PageWidth, PageHeight));
            AppLogger.LogInfo($"Scan PDF report written. Path={filePath}, Records={rows.Count}, Pages={pages.Count}");
            return filePath;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to write the scan PDF report.", ex);
            throw;
        }
    }

    /// <summary>
    /// Lays out the title block, then the table. Each page repeats the column header row and ends
    /// with a page number, so any single page still makes sense on its own.
    /// </summary>
    private static List<string> BuildPages(List<DeviceScanResult> rows, string scopeDescription)
    {
        var pages = new List<string>();
        var page = new StringBuilder();
        int y = PageHeight - Margin;
        int onlineCount = rows.Count(result => string.Equals(result.OnlineStatus, "Online", StringComparison.OrdinalIgnoreCase));
        int tableWidth = Columns.Sum(column => column.Width);

        void WriteText(string font, int size, int x, int baseline, string text)
        {
            page.Append("BT /").Append(font).Append(' ').Append(size)
                .Append(" Tf 1 0 0 1 ").Append(x).Append(' ').Append(baseline)
                .Append(" Tm (").Append(PdfDocumentBuilder.Escape(text)).Append(") Tj ET\n");
        }

        void FillRectangle(string rgb, int x, int top, int width, int height)
        {
            page.Append(rgb).Append(" rg ").Append(x).Append(' ').Append(top - height).Append(' ')
                .Append(width).Append(' ').Append(height).Append(" re f\n");
        }

        void WriteHeaderRow()
        {
            FillRectangle("0.576 0.773 0.992", Margin, y, tableWidth, RowHeight + 2);
            page.Append("0.118 0.251 0.686 rg\n");
            int x = Margin;
            foreach (ReportColumn column in Columns)
            {
                WriteText("F2", FontSize, x + 3, y - RowHeight + 2, column.Header);
                x += column.Width;
            }

            page.Append("0 0 0 rg\n");
            y -= RowHeight + 2;
        }

        void FinishPage()
        {
            page.Append("0.4 0.45 0.53 rg\n");
            WriteText("F1", 7, Margin, Margin - 18, $"NetScan - Mastermind Corp    Page {pages.Count + 1}");
            pages.Add(page.ToString());
            page.Clear();
            y = PageHeight - Margin;
        }

        // Title block on the first page only.
        page.Append("0.059 0.090 0.165 rg\n");
        WriteText("F2", 16, Margin, y - 14, "NetScan Scan Report");
        y -= 30;
        page.Append("0.2 0.255 0.333 rg\n");
        WriteText("F1", 9, Margin, y, $"Generated {DateTime.Now:yyyy-MM-dd HH:mm}    Scope: {scopeDescription}    Devices: {rows.Count}    Online: {onlineCount}");
        y -= 16;
        page.Append("0 0 0 rg\n");
        WriteHeaderRow();

        for (int index = 0; index < rows.Count; index++)
        {
            if (y - RowHeight < Margin)
            {
                FinishPage();
                WriteHeaderRow();
            }

            if (index % 2 == 1)
            {
                FillRectangle("0.937 0.965 1", Margin, y, tableWidth, RowHeight);
                page.Append("0 0 0 rg\n");
            }

            int x = Margin;
            foreach (ReportColumn column in Columns)
            {
                string value = Fit(column.Read(rows[index]) ?? string.Empty, column.Width - 6);
                WriteText("F1", FontSize, x + 3, y - RowHeight + 3, value);
                x += column.Width;
            }

            y -= RowHeight;
        }

        if (rows.Count == 0)
        {
            WriteText("F1", 9, Margin, y - 12, "No devices were found in this scan.");
        }

        FinishPage();
        return pages;
    }

    /// <summary>
    /// Shortens a value with "..." when it would overflow its column.
    /// </summary>
    private static string Fit(string value, int width)
    {
        string singleLine = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        int maxCharacters = Math.Max(3, (int)(width / AverageCharacterWidth));
        return singleLine.Length <= maxCharacters ? singleLine : singleLine[..(maxCharacters - 3)] + "...";
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }

    /// <summary>
    /// Sorts IPv4 addresses numerically (10.0.0.9 before 10.0.0.10). Anything else sorts last.
    /// </summary>
    private static long IpSortKey(string ipAddress)
    {
        return System.Net.IPAddress.TryParse(ipAddress, out System.Net.IPAddress? parsed) && parsed.GetAddressBytes().Length == 4
            ? BitConverter.ToUInt32(parsed.GetAddressBytes().Reverse().ToArray(), 0)
            : long.MaxValue;
    }

    private sealed record ReportColumn(string Header, int Width, Func<DeviceScanResult, string> Read);
}
