using System.Text.Json;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Persists lightweight device history between scans using a local JSON file.
/// This is intentionally simple and managed-only for the first asset-tracking version; a future SQL
/// implementation can reuse the same fields without changing the grid/export model.
/// </summary>
public sealed class AssetHistoryStore
{
    #region Constants

    private static readonly string HistoryFilePath = Path.Combine(AppLogger.BaseFolder, "AssetHistory.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    #endregion

    #region Private Fields

    private readonly object syncRoot = new();
    private Dictionary<string, AssetHistoryRecord> records = new(StringComparer.OrdinalIgnoreCase);
    private bool isLoaded;

    #endregion

    #region Public Methods

    /// <summary>
    /// Merges one scan result into the persisted asset history and stamps history fields onto it.
    /// Any IO or JSON error is logged and swallowed so history tracking never crashes the scanner.
    /// </summary>
    public void ApplyHistory(DeviceScanResult result)
    {
        try
        {
            lock (syncRoot)
            {
                EnsureLoaded();

                string key = BuildAssetKey(result);
                bool isOnline = IsOnline(result);
                DateTime now = DateTime.Now;

                if (!records.TryGetValue(key, out AssetHistoryRecord? record))
                {
                    record = new AssetHistoryRecord
                    {
                        AssetKey = key,
                        FirstSeen = now,
                        LastSeen = now,
                        SeenCount = 0,
                        WasOnlineLastScan = false
                    };

                    result.IsNewDevice = true;
                    result.StatusChanged = isOnline ? "NewOnlineDevice" : "NewOfflineDevice";
                }
                else
                {
                    result.IsNewDevice = false;
                    result.WasOnlineLastScan = record.WasOnlineLastScan;
                    result.StatusChanged = CalculateStatusChanged(record.WasOnlineLastScan, isOnline);
                }

                record.LastSeen = now;
                record.SeenCount++;
                record.WasOnlineLastScan = isOnline;
                record.LastIpAddress = result.IpAddress;
                record.MacAddress = result.MacAddress;
                record.ResolvedName = result.ResolvedName;

                records[key] = record;

                result.FirstSeen = record.FirstSeen;
                result.LastSeen = record.LastSeen;
                result.SeenCount = record.SeenCount;

                Save();
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to update asset history for {result.IpAddress}.", ex);
        }
    }

    /// <summary>
    /// Records results as offline after the scan found they were firewall replies, not devices.
    /// ApplyHistory already ran for them during the scan, so only the online flag and the status
    /// change are corrected; the seen count is not increased a second time.
    /// </summary>
    public void CorrectToOffline(IReadOnlyCollection<DeviceScanResult> results)
    {
        if (results.Count == 0)
        {
            return;
        }

        try
        {
            lock (syncRoot)
            {
                EnsureLoaded();

                foreach (DeviceScanResult result in results)
                {
                    if (records.TryGetValue(BuildAssetKey(result), out AssetHistoryRecord? record))
                    {
                        record.WasOnlineLastScan = false;
                    }

                    result.StatusChanged = result.IsNewDevice
                        ? "NewOfflineDevice"
                        : CalculateStatusChanged(result.WasOnlineLastScan, false);
                }

                Save();
            }

            AppLogger.LogInfo($"Asset history corrected to offline for {results.Count} firewall reply addresses.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to correct asset history for firewall reply addresses.", ex);
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Loads the history file once per application session. A corrupt file starts a fresh in-memory
    /// history after logging the problem so the current scan can continue.
    /// </summary>
    private void EnsureLoaded()
    {
        if (isLoaded)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(AppLogger.BaseFolder);
            if (File.Exists(HistoryFilePath))
            {
                string json = File.ReadAllText(HistoryFilePath);
                records = JsonSerializer.Deserialize<Dictionary<string, AssetHistoryRecord>>(json, JsonOptions)
                          ?? new Dictionary<string, AssetHistoryRecord>(StringComparer.OrdinalIgnoreCase);
            }

            AppLogger.LogInfo($"Asset history loaded. Records={records.Count}");
        }
        catch (Exception ex)
        {
            records = new Dictionary<string, AssetHistoryRecord>(StringComparer.OrdinalIgnoreCase);
            AppLogger.LogError("Asset history could not be loaded. Starting with an empty history.", ex);
        }
        finally
        {
            isLoaded = true;
        }
    }

    /// <summary>
    /// Writes the current history dictionary to disk. The caller already holds the sync lock.
    /// </summary>
    private void Save()
    {
        Directory.CreateDirectory(AppLogger.BaseFolder);
        string json = JsonSerializer.Serialize(records, JsonOptions);
        File.WriteAllText(HistoryFilePath, json);
    }

    private static string BuildAssetKey(DeviceScanResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.MacAddress))
        {
            return "MAC:" + NormalizeKey(result.MacAddress);
        }

        return "IP:" + NormalizeKey(result.IpAddress);
    }

    private static string NormalizeKey(string value)
    {
        return value.Trim().Replace("-", string.Empty).Replace(":", string.Empty).ToUpperInvariant();
    }

    private static bool IsOnline(DeviceScanResult result)
    {
        if (FirewallReplyDetector.IsFirewallReply(result))
        {
            return false;
        }

        return string.Equals(result.OnlineStatus, "Online", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(result.IcmpStatus, "Online", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(result.ArpStatus, "Online", StringComparison.OrdinalIgnoreCase) ||
               result.OpenPortCount > 0;
    }

    private static string CalculateStatusChanged(bool wasOnline, bool isOnline)
    {
        if (wasOnline == isOnline)
        {
            return "NoChange";
        }

        return wasOnline ? "WasOnlineNowOffline" : "WasOfflineNowOnline";
    }

    #endregion

    #region Private Types

    public sealed class AssetHistoryRecord
    {
        public string AssetKey { get; set; } = string.Empty;

        public DateTime FirstSeen { get; set; }

        public DateTime LastSeen { get; set; }

        public int SeenCount { get; set; }

        public bool WasOnlineLastScan { get; set; }

        public string LastIpAddress { get; set; } = string.Empty;

        public string MacAddress { get; set; } = string.Empty;

        public string ResolvedName { get; set; } = string.Empty;
    }

    #endregion
}
