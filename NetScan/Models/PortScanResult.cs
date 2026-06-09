namespace NetScan.Models;

/// <summary>
/// Represents the result of checking one port on one device.
/// Phase one stores port states directly on DeviceScanResult for grid/report simplicity, but this
/// model is kept available for the future native scanner bridge where individual port records may
/// arrive independently from C/C++ callbacks.
/// </summary>
public sealed class PortScanResult
{
    #region Public Properties

    public int Port { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string State { get; set; } = "Not Checked";

    public string Notes { get; set; } = string.Empty;

    #endregion
}
