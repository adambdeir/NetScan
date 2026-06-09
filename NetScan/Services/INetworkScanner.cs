using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Defines the scanner contract used by MainForm.
/// The UI depends on this interface instead of a concrete scanner so phase two can replace the mock
/// scanner with a C/C++ P/Invoke or CLI bridge without rewriting the UI workflow.
/// </summary>
public interface INetworkScanner
{
    #region Scan Contract

    /// <summary>
    /// Runs a network scan asynchronously and reports progress/results back through IProgress.
    /// </summary>
    Task ScanAsync(ScanRequest request, IProgress<ScanProgressUpdate> progress, CancellationToken cancellationToken);

    #endregion
}
