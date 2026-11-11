namespace NetScan.Models;

/// <summary>
/// Captures metadata that applies to every device emitted by one scan run.
/// Keeping this separate from the UI controls lets the scanner stamp results consistently for
/// grid display, CSV export, Excel export, and future SQL storage.
/// </summary>
public sealed class ScanRunContext
{
    #region Public Properties

    public string ScanId { get; init; } = Guid.NewGuid().ToString("D");

    public DateTime ScanStartedAt { get; init; } = DateTime.Now;

    public string ScannerHostName { get; init; } = string.Empty;

    public string ScannerIPAddress { get; init; } = string.Empty;

    public string SubnetCIDR { get; init; } = string.Empty;

    public string ProbeProfile { get; init; } = "Standard";

    #endregion
}
