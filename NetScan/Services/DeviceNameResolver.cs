using System.Net;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Managed, timeout-safe enrichment that runs AFTER the native asset has been converted.
/// It only fills gaps the native layered resolver could not (for example a managed DNS reverse
/// lookup when no PTR was found natively) and normalizes manufacturer/name/notes for display.
///
/// Guarantees:
///   * Never overwrites a stronger native result with a weaker/blank value.
///   * Never blocks the UI thread (callers invoke it on a background task with cancellation).
///   * Every online device ends with a populated Manufacturer ("Unknown Manufacturer" if none).
/// </summary>
public sealed class DeviceNameResolver
{
    #region Constants

    private const int ReverseDnsTimeoutMs = 1000;

    #endregion

    #region Public Methods

    /// <summary>
    /// Enriches one device result. The same instance is returned (mutated in place) for convenience.
    /// </summary>
    public async Task<DeviceScanResult> EnrichAsync(DeviceScanResult result, CancellationToken cancellationToken)
    {
        try
        {
            await TryFillReverseDnsAsync(result, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Managed enrichment failed for {result.IpAddress}.", ex);
        }

        NormalizeFields(result);
        return result;
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Attempts a managed reverse DNS lookup only when the native layer produced no name.
    /// The lookup is bounded by a timeout so a slow resolver never freezes enrichment.
    /// </summary>
    private static async Task TryFillReverseDnsAsync(DeviceScanResult result, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(result.ResolvedName) && !string.IsNullOrWhiteSpace(result.HostName))
        {
            return;
        }

        if (!IPAddress.TryParse(result.IpAddress, out IPAddress? ipAddress))
        {
            return;
        }

        string? dnsName = await ReverseDnsWithTimeoutAsync(ipAddress, cancellationToken);
        if (string.IsNullOrWhiteSpace(dnsName))
        {
            return;
        }

        // Do not overwrite a stronger native HostName/ResolvedName.
        if (string.IsNullOrWhiteSpace(result.HostName))
        {
            result.HostName = dnsName;
        }

        if (string.IsNullOrWhiteSpace(result.ResolvedName))
        {
            result.ResolvedName = dnsName;
            if (string.IsNullOrWhiteSpace(result.NameSource))
            {
                result.NameSource = "Reverse DNS (managed)";
            }
        }
        else
        {
            result.DiscoveryNotes = AppendNote(result.DiscoveryNotes, $"Managed reverse DNS also reported: {dnsName}");
        }
    }

    /// <summary>
    /// Runs Dns.GetHostEntryAsync but gives up after a fixed timeout to keep enrichment responsive.
    /// </summary>
    private static async Task<string?> ReverseDnsWithTimeoutAsync(IPAddress ipAddress, CancellationToken cancellationToken)
    {
        try
        {
            Task<IPHostEntry> lookupTask = Dns.GetHostEntryAsync(ipAddress);
            Task completed = await Task.WhenAny(lookupTask, Task.Delay(ReverseDnsTimeoutMs, cancellationToken));

            if (completed != lookupTask)
            {
                _ = ObserveLateDnsFailureAsync(lookupTask);
                return null;
            }

            IPHostEntry hostEntry = await lookupTask;
            string hostName = hostEntry.HostName;
            return string.IsNullOrWhiteSpace(hostName) ? null : hostName.Trim();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // No PTR record, timeout, or transient resolver failure: treated as "no name", not an error.
        }

        return null;
    }

    /// <summary>
    /// Observes a DNS lookup that completed after NetScan's timeout window.
    /// This prevents late resolver failures from becoming unobserved task exceptions on the finalizer
    /// thread while still letting scan enrichment move on quickly.
    /// </summary>
    private static async Task ObserveLateDnsFailureAsync(Task<IPHostEntry> lookupTask)
    {
        try
        {
            await lookupTask;
        }
        catch
        {
            // Late DNS failure is already represented as "no name resolved".
        }
    }

    /// <summary>
    /// Normalizes manufacturer/vendor/name/notes so the grid never shows blank required fields.
    /// </summary>
    private static void NormalizeFields(DeviceScanResult result)
    {
        result.Manufacturer = NormalizeManufacturer(result.Manufacturer);
        result.Vendor = string.IsNullOrWhiteSpace(result.Vendor) ? "Unknown Vendor" : result.Vendor.Trim();
        result.ResolvedName = result.ResolvedName?.Trim() ?? string.Empty;
        result.HostName = result.HostName?.Trim() ?? string.Empty;
        result.NetBiosName = result.NetBiosName?.Trim() ?? string.Empty;
        result.DiscoveryNotes = result.DiscoveryNotes?.Trim() ?? string.Empty;

        bool isOnline = string.Equals(result.OnlineStatus, "Online", StringComparison.OrdinalIgnoreCase);
        if (isOnline && string.IsNullOrWhiteSpace(result.Manufacturer))
        {
            result.Manufacturer = "Unknown Manufacturer";
        }

        if (isOnline && string.IsNullOrWhiteSpace(result.ResolvedName) && string.IsNullOrWhiteSpace(result.DiscoveryNotes))
        {
            result.DiscoveryNotes = "Online device with no name resolved by any discovery method.";
        }
    }

    /// <summary>
    /// Returns "Unknown Manufacturer" for blank input, otherwise the trimmed value.
    /// </summary>
    private static string NormalizeManufacturer(string? manufacturer)
    {
        return string.IsNullOrWhiteSpace(manufacturer)
            ? "Unknown Manufacturer"
            : manufacturer.Trim();
    }

    /// <summary>
    /// Appends a note fragment with a consistent separator while skipping blanks.
    /// </summary>
    private static string AppendNote(string existingNotes, string note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return existingNotes;
        }

        return string.IsNullOrWhiteSpace(existingNotes) ? note : existingNotes + " | " + note;
    }

    #endregion
}
