namespace NetScan.Models;

/// <summary>
/// Carries scanner progress from the worker layer to the WinForms UI.
/// This object is reported through IProgress&lt;T&gt; so MainForm can update controls on the UI thread
/// without directly touching controls from background scan code.
/// </summary>
public sealed class ScanProgressUpdate
{
    #region Public Properties

    public int PercentComplete { get; set; }

    public string Message { get; set; } = string.Empty;

    public DeviceScanResult? DeviceResult { get; set; }

    public bool IsCompleted { get; set; }

    public bool HasError { get; set; }

    public string? ErrorMessage { get; set; }

    #endregion
}
