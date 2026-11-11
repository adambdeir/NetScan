using NetScan.Models;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NetScan.Services;

/// <summary>
/// Bridges the managed WinForms scanner contract to the native NetScanNative C ABI.
/// MainForm remains insulated from P/Invoke details and receives only ScanProgressUpdate objects.
/// </summary>
public sealed class NativeNetworkScannerBridge : INetworkScanner
{
    #region Constants

    private static readonly int[] DefaultPorts =
    {
        21,
        22,
        23,
        25,
        53,
        80,
        135,
        139,
        443,
        445,
        554,
        8080,
        3389,
        8443
    };

    #endregion

    #region Private Callback Fields

    private NativeScannerInterop.NativeProgressCallback? _progressCallback;
    private NativeScannerInterop.NativeAssetCallback? _assetCallback;
    private NativeScannerInterop.NativeLogCallback? _logCallback;
    private int _lastPercentComplete;

    #endregion

    #region Private Fields

    private readonly INetworkScanner fallbackScanner;

    #endregion

    #region Constructors

    /// <summary>
    /// Creates the bridge with a mock fallback so phase-one UI testing can continue until native code exists.
    /// </summary>
    public NativeNetworkScannerBridge()
    {
        fallbackScanner = new MockNetworkScanner();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Runs the native scanner on a background task and marshals callback results back through IProgress.
    /// The Progress object was created on the UI thread by MainForm, so its Report calls are UI-safe.
    /// </summary>
    public async Task ScanAsync(ScanRequest request, IProgress<ScanProgressUpdate> progress, CancellationToken cancellationToken)
    {
        try
        {
            AppLogger.LogInfo("Starting native network scan.");

            _lastPercentComplete = 0;
            NativeScannerInterop.ResetCancelScan();
            AppLogger.LogInfo($"Native scanner version: {GetNativeScannerVersion()}");

            using CancellationTokenRegistration registration = cancellationToken.Register(() =>
            {
                AppLogger.LogWarning("Cancellation requested. Forwarding cancel request to native scanner.");
                NativeScannerInterop.RequestCancelScan();
            });

            NativeScannerInterop.NativeScanOptions options = BuildNativeOptions(request);
            KeepCallbacksAlive(progress);

            // Step 1: StartNetworkScan is intentionally blocking on the native side.
            // Step 2: Task.Run keeps the WinForms message pump responsive.
            // Step 3: Native callbacks report through IProgress, which marshals back to the UI thread.
            int resultCode = await Task.Run(() =>
            {
                return NativeScannerInterop.StartNetworkScan(
                    ref options,
                    _progressCallback!,
                    _assetCallback!,
                    _logCallback!);
            }, cancellationToken);

            if (resultCode == 1 || cancellationToken.IsCancellationRequested)
            {
                progress.Report(new ScanProgressUpdate
                {
                    Message = "Scan cancelled.",
                    IsCompleted = true
                });

                return;
            }

            if (resultCode < 0)
            {
                if (ShouldFallbackForNativeError(resultCode))
                {
                    AppLogger.LogWarning($"Native scanner returned initialization error code {resultCode}. Falling back to mock scanner.");
                    await fallbackScanner.ScanAsync(request, progress, cancellationToken);
                    return;
                }

                throw new InvalidOperationException($"Native scanner returned error code {resultCode}.");
            }

            if (resultCode != 0)
            {
                throw new InvalidOperationException($"Native scanner returned error code {resultCode}.");
            }

            progress.Report(new ScanProgressUpdate
            {
                PercentComplete = 100,
                Message = "Native scan completed.",
                IsCompleted = true
            });
        }
        catch (DllNotFoundException ex)
        {
            AppLogger.LogError("Native scanner DLL was not found. Falling back to mock scanner.", ex);
            await fallbackScanner.ScanAsync(request, progress, cancellationToken);
        }
        catch (EntryPointNotFoundException ex)
        {
            AppLogger.LogError("Native scanner DLL export was not found. Falling back to mock scanner.", ex);
            await fallbackScanner.ScanAsync(request, progress, cancellationToken);
        }
        catch (BadImageFormatException ex)
        {
            AppLogger.LogError("Native scanner DLL architecture mismatch. Check x64/x86 platform settings.", ex);
            throw;
        }
        catch (OperationCanceledException)
        {
            AppLogger.LogWarning("Native scan operation cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Native scan failed.", ex);
            throw;
        }
        finally
        {
            ClearCallbacks();
        }
    }

    #endregion

    #region Native Callback Setup

    /// <summary>
    /// Stores delegate instances in fields so the garbage collector cannot collect them while
    /// native worker threads are still calling back into managed code.
    /// </summary>
    private void KeepCallbacksAlive(IProgress<ScanProgressUpdate> progress)
    {
        _progressCallback = (percent, message) =>
        {
            int boundedPercent = Math.Max(0, Math.Min(100, percent));
            Volatile.Write(ref _lastPercentComplete, boundedPercent);

            progress.Report(new ScanProgressUpdate
            {
                PercentComplete = boundedPercent,
                Message = message ?? string.Empty
            });
        };

        _assetCallback = assetPointer =>
        {
            if (assetPointer == IntPtr.Zero)
            {
                return;
            }

            try
            {
                NativeScannerInterop.NativeDiscoveredAsset nativeAsset =
                    Marshal.PtrToStructure<NativeScannerInterop.NativeDiscoveredAsset>(assetPointer);

                DeviceScanResult managedResult = ConvertNativeAsset(nativeAsset);

                progress.Report(new ScanProgressUpdate
                {
                    PercentComplete = Volatile.Read(ref _lastPercentComplete),
                    Message = $"Discovered asset: {managedResult.IpAddress}",
                    DeviceResult = managedResult
                });
            }
            catch (Exception ex)
            {
                AppLogger.LogError("Failed to marshal native asset callback.", ex);
            }
        };

        _logCallback = message =>
        {
            AppLogger.LogInfo("[Native] " + (message ?? string.Empty));
        };
    }

    /// <summary>
    /// Releases managed callback references after native scanning has stopped.
    /// </summary>
    private void ClearCallbacks()
    {
        _progressCallback = null;
        _assetCallback = null;
        _logCallback = null;
    }

    #endregion

    #region Native Option Mapping

    /// <summary>
    /// Converts the UI scan request into a fixed-size native options struct.
    /// Defaults keep the native scanner bounded and intentionally avoid full 65,535-port sweeps.
    /// </summary>
    private static NativeScannerInterop.NativeScanOptions BuildNativeOptions(ScanRequest request)
    {
        // The native target string is either an "IPv4/prefix" CIDR or an inclusive "startIP-endIP"
        // range. IpRangeHelper on the native side auto-detects the form by the '-' separator.
        string targetSpec;
        if (request.UseIpRange)
        {
            if (string.IsNullOrWhiteSpace(request.RangeStartIp) || string.IsNullOrWhiteSpace(request.RangeEndIp))
            {
                throw new InvalidOperationException("IP range scan requires both a start and end address.");
            }

            targetSpec = $"{request.RangeStartIp}-{request.RangeEndIp}";
        }
        else
        {
            if (request.Cidr < 12 || request.Cidr > 32)
            {
                throw new InvalidOperationException("The native scanner supports CIDR prefixes between /12 and /32, or an explicit IP range.");
            }

            targetSpec = $"{request.SubnetAddress}/{request.Cidr}";
        }

        int[] ports = new int[32];
        List<int> requestedPorts = request.PortsToScan.Count > 0
            ? request.PortsToScan
            : DefaultPorts.ToList();

        int portCount = Math.Min(requestedPorts.Count, ports.Length);
        for (int index = 0; index < portCount; index++)
        {
            ports[index] = requestedPorts[index];
        }

        return new NativeScannerInterop.NativeScanOptions
        {
            SubnetCidr = targetSpec,
            Ports = ports,
            PortCount = portCount,
            TcpTimeoutMs = 300,
            IcmpTimeoutMs = 500,
            SnmpTimeoutMs = request.SnmpTimeoutMs > 0 ? request.SnmpTimeoutMs : 750,
            MaxWorkerThreads = request.MaxInFlightHosts > 0 ? request.MaxInFlightHosts : 64,
            IncludeArp = 1,
            IncludeIcmp = request.IncludeIcmp ? 1 : 0,
            IncludeTcp = 1,
            IncludeBanners = 1,
            IncludeSnmp = request.UseSnmp ? 1 : 0,

            // Deep Probe option flags. ToNativeFlag keeps the C# bool -> native int mapping explicit.
            UseDeepProbe = ToNativeFlag(request.UseDeepProbe),
            UseReverseDns = ToNativeFlag(request.UseReverseDns),
            UseNetBios = ToNativeFlag(request.UseNetBios),
            UseMdns = ToNativeFlag(request.UseMdns),
            UseLlmnR = ToNativeFlag(request.UseLlmnR),
            UseSnmp = ToNativeFlag(request.UseSnmp),
            UseSsdp = ToNativeFlag(request.UseSsdp),
            UseWsDiscovery = ToNativeFlag(request.UseWsDiscovery),
            UseHttpInspection = ToNativeFlag(request.UseHttpInspection),
            UseTlsCertificateInspection = ToNativeFlag(request.UseTlsCertificateInspection),
            NameProbeTimeoutMs = request.NameProbeTimeoutMs > 0 ? request.NameProbeTimeoutMs : 1000,
            UdpDiscoveryTimeoutMs = request.UdpDiscoveryTimeoutMs > 0 ? request.UdpDiscoveryTimeoutMs : 1000,
            SnmpCommunity = string.IsNullOrWhiteSpace(request.SnmpCommunity) ? "public" : request.SnmpCommunity,
            MaxGlobalProbesPerSecond = request.MaxGlobalProbesPerSecond,
            MaxPer24ProbesPerSecond = request.MaxPer24ProbesPerSecond,
            MaxInFlightHosts = request.MaxInFlightHosts,
            ConnectRetries = request.ConnectRetries,
            RandomizeOrder = ToNativeFlag(request.RandomizeOrder),
            RandomSeed = request.RandomSeed,
            ShardCount = request.ShardCount,
            ShardIndex = request.ShardIndex,
            UseSynScan = ToNativeFlag(request.UseSynScan),
            AdditionalTargets = request.AdditionalTargets ?? string.Empty,
            Exclusions = request.Exclusions ?? string.Empty
        };
    }

    /// <summary>
    /// Maps a managed bool option to the native int flag the C ABI expects (1 = enabled, 0 = disabled).
    /// </summary>
    private static int ToNativeFlag(bool value)
    {
        return value ? 1 : 0;
    }

    #endregion

    #region Native Result Mapping

    /// <summary>
    /// Converts one native callback payload into the existing grid/report model used by MainForm.
    /// </summary>
    private static DeviceScanResult ConvertNativeAsset(NativeScannerInterop.NativeDiscoveredAsset nativeAsset)
    {
        Dictionary<int, string> portStates = new();
        NativeScannerInterop.NativePortResult[] nativePorts = nativeAsset.Ports ?? Array.Empty<NativeScannerInterop.NativePortResult>();
        int portCount = Math.Min(nativeAsset.PortCount, nativePorts.Length);
        string notes = nativeAsset.Notes ?? string.Empty;

        for (int index = 0; index < portCount; index++)
        {
            NativeScannerInterop.NativePortResult port = nativePorts[index];
            string state = ConvertPortState(port.State);
            portStates[port.Port] = state;

            if (!string.IsNullOrWhiteSpace(port.Banner))
            {
                string bannerNote = $"{port.Port}/{port.ServiceName}: {port.Banner}";
                if (!notes.Contains(port.Banner, StringComparison.OrdinalIgnoreCase))
                {
                    notes = AppendNote(notes, bannerNote);
                }
            }
        }

        // Manufacturer/Vendor normalization. Prefer the dedicated native Manufacturer field, falling
        // back to Vendor, and never bind a blank value to the grid.
        string manufacturer = NormalizeManufacturer(
            FirstNonBlank(nativeAsset.Manufacturer, nativeAsset.Vendor));

        // ResolvedName is the strongest name the native layered resolver found. HostName/NetBIOS are
        // kept as their own columns, but ResolvedName falls back through them so it is never blank
        // when any name was discovered.
        string resolvedName = FirstNonBlank(
            nativeAsset.ResolvedName,
            nativeAsset.HostName,
            nativeAsset.NetBiosName);

        // Combine the rich native discovery notes with the per-port banner notes for one Notes column,
        // while keeping DiscoveryNotes available as its own column.
        string discoveryNotes = nativeAsset.DiscoveryNotes ?? string.Empty;
        string combinedNotes = AppendNote(discoveryNotes, notes);

        return new DeviceScanResult
        {
            IpAddress = ConvertIpAddress(nativeAsset.IpAddressNbo),
            OnlineStatus = FirstNonBlankOrDefault(nativeAsset.OnlineStatus, nativeAsset.IsAlive == 1 ? "Online" : "No Response"),
            IcmpStatus = FirstNonBlankOrDefault(nativeAsset.IcmpStatusText, ConvertHostStatus(nativeAsset.IcmpStatus)),
            ArpStatus = FirstNonBlankOrDefault(nativeAsset.ArpStatusText, ConvertHostStatus(nativeAsset.ArpStatus)),
            MacAddress = nativeAsset.MacText ?? string.Empty,
            Manufacturer = manufacturer,
            ManufacturerSource = nativeAsset.ManufacturerSource ?? string.Empty,
            ResolvedName = resolvedName,
            NameSource = nativeAsset.NameSource ?? string.Empty,
            HostName = nativeAsset.HostName ?? string.Empty,
            NetBiosName = nativeAsset.NetBiosName ?? string.Empty,
            Vendor = NormalizeVendor(nativeAsset.Vendor),
            Model = nativeAsset.Model ?? string.Empty,
            FirmwareOrOs = nativeAsset.FirmwareOrOs ?? string.Empty,
            DeviceType = FirstNonBlankOrDefault(nativeAsset.DeviceType, "Unknown"),
            PortStates = portStates,
            LastResponseTime = ConvertLastResponseTime(nativeAsset.LastResponseUtc),
            DiscoveryNotes = discoveryNotes,
            Notes = combinedNotes,
            IcmpRoundTripMs = nativeAsset.IcmpRoundTripMs > 0 ? nativeAsset.IcmpRoundTripMs : null,
            Ttl = nativeAsset.Ttl > 0 ? nativeAsset.Ttl : null,
            HttpTitle = nativeAsset.HttpTitle ?? string.Empty,
            HttpServerHeader = nativeAsset.HttpServerHeader ?? string.Empty,
            SshBanner = nativeAsset.SshBanner ?? string.Empty,
            SnmpSysName = nativeAsset.SnmpSysName ?? string.Empty,
            SnmpSysDescr = nativeAsset.SnmpSysDescr ?? string.Empty,
            SnmpSysObjectId = nativeAsset.SnmpSysObjectId ?? string.Empty
        };
    }

    /// <summary>
    /// Returns the first value that is not null/blank, trimmed. Used so a weaker/blank native field
    /// never overwrites a stronger one when converting the asset.
    /// </summary>
    private static string FirstNonBlank(params string?[] values)
    {
        foreach (string? value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Like FirstNonBlank but guarantees a non-empty result by using the supplied default.
    /// </summary>
    private static string FirstNonBlankOrDefault(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    /// <summary>
    /// Converts native network-byte-order IPv4 into the display string expected by the WinForms grid.
    /// </summary>
    private static string ConvertIpAddress(uint ipAddressNbo)
    {
        // Native sends the IPv4 value in network byte order. After P/Invoke reads the uint on a
        // little-endian machine, BitConverter.GetBytes returns the octets in display order.
        byte[] bytes = BitConverter.GetBytes(ipAddressNbo);
        return new System.Net.IPAddress(bytes).ToString();
    }

    /// <summary>
    /// Normalizes the manufacturer text for the grid/report. Every online device must show a value,
    /// so a blank manufacturer becomes "Unknown Manufacturer" rather than an empty cell.
    /// </summary>
    private static string NormalizeManufacturer(string? manufacturer)
    {
        return string.IsNullOrWhiteSpace(manufacturer)
            ? "Unknown Manufacturer"
            : manufacturer.Trim();
    }

    /// <summary>
    /// Normalizes the vendor text. Defaults to "Unknown Vendor" so the column is never blank.
    /// </summary>
    private static string NormalizeVendor(string? vendor)
    {
        return string.IsNullOrWhiteSpace(vendor)
            ? "Unknown Vendor"
            : vendor.Trim();
    }

    /// <summary>
    /// Reads the native version string for diagnostics and handles bad native strings safely.
    /// </summary>
    private static string GetNativeScannerVersion()
    {
        IntPtr versionPointer = NativeScannerInterop.GetScannerVersion();
        return Marshal.PtrToStringAnsi(versionPointer) ?? "Unknown native scanner version";
    }

    /// <summary>
    /// Only startup/load style native failures fall back to the mock scanner. Runtime scan errors
    /// should be visible to the operator and the log so production issues are not hidden.
    /// </summary>
    private static bool ShouldFallbackForNativeError(int resultCode)
    {
        return resultCode == -1 || resultCode == -2;
    }

    /// <summary>
    /// Maps native host status into the existing user-facing ICMP status text.
    /// </summary>
    private static string ConvertHostStatus(int state)
    {
        return state switch
        {
            1 => "Online",
            2 => "No Reply",
            3 => "Error",
            _ => "Not Checked"
        };
    }

    /// <summary>
    /// Maps native TCP states into readable grid/report values.
    /// </summary>
    private static string ConvertPortState(int state)
    {
        return state switch
        {
            1 => "Open",
            2 => "Closed",
            3 => "Filtered",
            4 => "TimedOut",
            5 => "Error",
            _ => "Not Checked"
        };
    }

    /// <summary>
    /// Parses the native UTC timestamp without showing raw parsing failures to the operator.
    /// </summary>
    private static DateTime? ConvertLastResponseTime(string? lastResponseUtc)
    {
        if (DateTime.TryParse(lastResponseUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTime parsed))
        {
            return parsed.ToLocalTime();
        }

        return null;
    }

    /// <summary>
    /// Appends notes using a consistent separator while avoiding blank fragments.
    /// </summary>
    private static string AppendNote(string existingNotes, string note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return existingNotes;
        }

        if (string.IsNullOrWhiteSpace(existingNotes))
        {
            return note;
        }

        return existingNotes + " | " + note;
    }

    #endregion
}
