using System.Net;
using System.Text.RegularExpressions;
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

    private static readonly Regex HttpLocationRegex = new(
        @"HTTP Location:\s*(\S+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly object HostsFileSync = new();
    private static Dictionary<string, List<string>>? hostsFileNamesByIp;

    #endregion

    #region Public Methods

    /// <summary>
    /// Enriches one device result. The same instance is returned (mutated in place) for convenience.
    /// </summary>
    public async Task<DeviceScanResult> EnrichAsync(DeviceScanResult result, CancellationToken cancellationToken)
    {
        try
        {
            TryFillHostsFileName(result);
            TryFillHttpLocationName(result);
            await TryFillReverseDnsAsync(result, cancellationToken);
            await TryConfirmForwardDnsAsync(result, cancellationToken);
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
    /// Fills a blank host name from this computer's hosts file. Browsers use the same file for
    /// names such as ai-server that were never published as PTR records.
    /// </summary>
    private static void TryFillHostsFileName(DeviceScanResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.HostName) && !string.IsNullOrWhiteSpace(result.ResolvedName))
        {
            return;
        }

        Dictionary<string, List<string>> map = LoadHostsFile();
        if (!map.TryGetValue(result.IpAddress, out List<string>? names) || names.Count == 0)
        {
            return;
        }

        string best = names.FirstOrDefault(name => name.Contains('.', StringComparison.Ordinal)) ?? names[0];
        ApplyNameIfEmpty(result, best, "Hosts file");
    }

    /// <summary>
    /// Pulls a host name out of an HTTP Location redirect already captured in discovery notes.
    /// </summary>
    private static void TryFillHttpLocationName(DeviceScanResult result)
    {
        if (string.IsNullOrWhiteSpace(result.DiscoveryNotes))
        {
            return;
        }

        Match match = HttpLocationRegex.Match(result.DiscoveryNotes);
        if (!match.Success)
        {
            return;
        }

        string? host = ExtractHostFromUrl(match.Groups[1].Value);
        if (string.IsNullOrWhiteSpace(host))
        {
            return;
        }

        ApplyNameIfEmpty(result, host, "HTTP Location");
    }

    /// <summary>
    /// Confirms candidate names with a forward lookup (hosts file + DNS search suffixes + A records).
    /// A confirmed FQDN is preferred over a short name.
    /// </summary>
    private static async Task TryConfirmForwardDnsAsync(DeviceScanResult result, CancellationToken cancellationToken)
    {
        var candidates = new[] { result.HostName, result.NetBiosName, result.ResolvedName, result.SnmpSysName }
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim().TrimEnd('.'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (string candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? confirmed = await ForwardDnsWithTimeoutAsync(candidate, result.IpAddress, cancellationToken);
            if (string.IsNullOrWhiteSpace(confirmed))
            {
                continue;
            }

            ApplyNameIfEmpty(result, confirmed, "Forward DNS");
            if (string.IsNullOrWhiteSpace(result.HostName) ||
                (!result.HostName.Contains('.', StringComparison.Ordinal) && confirmed.Contains('.', StringComparison.Ordinal)))
            {
                result.HostName = confirmed;
            }
        }
    }

    /// <summary>
    /// Resolves a name and returns it only when one of the addresses matches the scanned IP.
    /// </summary>
    private static async Task<string?> ForwardDnsWithTimeoutAsync(
        string name,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        try
        {
            Task<IPHostEntry> lookupTask = Dns.GetHostEntryAsync(name);
            Task completed = await Task.WhenAny(lookupTask, Task.Delay(ReverseDnsTimeoutMs, cancellationToken));
            if (completed != lookupTask)
            {
                _ = ObserveLateDnsFailureAsync(lookupTask);
                return null;
            }

            IPHostEntry entry = await lookupTask;
            bool matches = entry.AddressList.Any(address =>
                string.Equals(address.ToString(), ipAddress, StringComparison.OrdinalIgnoreCase));
            if (!matches)
            {
                return null;
            }

            string hostName = string.IsNullOrWhiteSpace(entry.HostName) ? name : entry.HostName.Trim().TrimEnd('.');
            return string.IsNullOrWhiteSpace(hostName) ? null : hostName;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Sets HostName/ResolvedName only when they are still blank.
    /// </summary>
    private static void ApplyNameIfEmpty(DeviceScanResult result, string name, string source)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(result.HostName))
        {
            result.HostName = name;
        }

        if (string.IsNullOrWhiteSpace(result.ResolvedName))
        {
            result.ResolvedName = name;
            if (string.IsNullOrWhiteSpace(result.NameSource))
            {
                result.NameSource = source;
            }
        }
        else if (!string.Equals(result.ResolvedName, name, StringComparison.OrdinalIgnoreCase))
        {
            result.DiscoveryNotes = AppendNote(result.DiscoveryNotes, $"{source} also reported: {name}");
        }
    }

    /// <summary>
    /// Reads the Windows hosts file once and maps IPv4 addresses to names.
    /// </summary>
    private static Dictionary<string, List<string>> LoadHostsFile()
    {
        lock (HostsFileSync)
        {
            if (hostsFileNamesByIp != null)
            {
                return hostsFileNamesByIp;
            }

            hostsFileNamesByIp = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (!File.Exists(path))
                {
                    return hostsFileNamesByIp;
                }

                foreach (string rawLine in File.ReadAllLines(path))
                {
                    string line = rawLine;
                    int comment = line.IndexOf('#');
                    if (comment >= 0)
                    {
                        line = line[..comment];
                    }

                    string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2 || !IPAddress.TryParse(parts[0], out IPAddress? ip) ||
                        ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        continue;
                    }

                    string key = ip.ToString();
                    if (!hostsFileNamesByIp.TryGetValue(key, out List<string>? names))
                    {
                        names = new List<string>();
                        hostsFileNamesByIp[key] = names;
                    }

                    for (int index = 1; index < parts.Length; index++)
                    {
                        string host = parts[index].Trim().TrimEnd('.');
                        if (!string.IsNullOrWhiteSpace(host) && !names.Contains(host, StringComparer.OrdinalIgnoreCase))
                        {
                            names.Add(host);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError("Failed to read the hosts file for name enrichment.", ex);
            }

            return hostsFileNamesByIp;
        }
    }

    /// <summary>
    /// Returns the host label from an HTTP URL, or null when the URL points at a raw IP.
    /// </summary>
    private static string? ExtractHostFromUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        string text = url.Trim();
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "http://" + text.TrimStart('/');
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri))
        {
            return null;
        }

        string host = uri.IdnHost;
        if (string.IsNullOrWhiteSpace(host) || IPAddress.TryParse(host, out _))
        {
            return null;
        }

        return host.Trim().TrimEnd('.');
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
