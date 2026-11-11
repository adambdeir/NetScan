using System.Runtime.InteropServices;

namespace NetScan.Services;

/// <summary>
/// Defines the stable P/Invoke boundary for NetScanNative.dll.
/// Keep this file focused on unmanaged declarations only so NativeNetworkScannerBridge can own
/// validation, logging, cancellation, and model conversion.
/// </summary>
internal static class NativeScannerInterop
{
    #region Constants

    private const string DllName = "NetScanNative.dll";

    #endregion

    #region Constructors

    /// <summary>
    /// Registers the single-file DLL loader before any P/Invoke into NetScanNative.dll.
    /// The static constructor runs on first use, which is earlier than the first native call.
    /// </summary>
    static NativeScannerInterop()
    {
        BundledFilesInstaller.RegisterNativeLibrary();
    }

    #endregion

    #region Native Enums

    internal enum NativePortState
    {
        NotChecked = 0,
        Open = 1,
        Closed = 2,
        Filtered = 3,
        TimedOut = 4,
        Error = 5
    }

    internal enum NativeHostStatus
    {
        Unknown = 0,
        Alive = 1,
        NoResponse = 2,
        Error = 3
    }

    #endregion

    #region Native Structs

    // IMPORTANT INTEROP CONTRACT:
    //   * These structs MUST stay byte-for-byte identical to the matching structs in NetScanNative.h.
    //   * The native side uses #pragma pack(push, 1); the managed side MUST keep Pack = 1.
    //   * If you add/remove/reorder a native field, you MUST mirror it here in the SAME order.
    //   * Native char buffers are always null-terminated before the callback, so ByValTStr is safe.
    //   * Do not change SizeConst values without changing the matching native array size.

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    internal struct NativeScanOptions
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string SubnetCidr;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public int[] Ports;

        public int PortCount;
        public int TcpTimeoutMs;
        public int IcmpTimeoutMs;
        public int SnmpTimeoutMs;
        public int MaxWorkerThreads;
        public int IncludeArp;
        public int IncludeIcmp;
        public int IncludeTcp;
        public int IncludeBanners;
        public int IncludeSnmp;

        // Deep Probe option flags. Order must match NativeScanOptions in NetScanNative.h exactly.
        public int UseDeepProbe;
        public int UseReverseDns;
        public int UseNetBios;
        public int UseMdns;
        public int UseLlmnR;
        public int UseSnmp;
        public int UseSsdp;
        public int UseWsDiscovery;
        public int UseHttpInspection;
        public int UseTlsCertificateInspection;
        public int NameProbeTimeoutMs;
        public int UdpDiscoveryTimeoutMs;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string SnmpCommunity;

        // Appended in the same order as NativeScanOptions in NetScanNative.h.
        public int MaxGlobalProbesPerSecond;
        public int MaxPer24ProbesPerSecond;
        public int MaxInFlightHosts;
        public int ConnectRetries;
        public int RandomizeOrder;
        public int RandomSeed;
        public int ShardCount;
        public int ShardIndex;
        public int UseSynScan;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string AdditionalTargets;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string Exclusions;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    internal struct NativePortResult
    {
        public int Port;
        public int State;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string ServiceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string Banner;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    internal struct NativeDiscoveredAsset
    {
        public uint IpAddressNbo;
        public int IsAlive;
        public int ArpStatus;
        public int IcmpStatus;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] MacAddress;

        public int MacLength;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 18)]
        public string MacText;

        // Human-readable status text produced by the native engine.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string OnlineStatus;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string ArpStatusText;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string IcmpStatusText;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string HostName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string NetBiosName;

        // ResolvedName is the best name found by the layered Deep Probe resolver.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string ResolvedName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string NameSource;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Manufacturer;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string ManufacturerSource;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Vendor;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Model;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string FirmwareOrOs;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string DeviceType;

        public int PortCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public NativePortResult[] Ports;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string LastResponseUtc;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string Notes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 1024)]
        public string DiscoveryNotes;

        public int IcmpRoundTripMs;
        public int Ttl;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string HttpTitle;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string HttpServerHeader;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string SshBanner;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string SnmpSysName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string SnmpSysDescr;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string SnmpSysObjectId;
    }

    #endregion

    #region Native Callback Delegates

    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    internal delegate void NativeProgressCallback(int percentComplete, string message);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate void NativeAssetCallback(IntPtr assetPointer);

    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    internal delegate void NativeLogCallback(string message);

    #endregion

    #region Native Exports

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    internal static extern int StartNetworkScan(
        ref NativeScanOptions options,
        NativeProgressCallback progressCallback,
        NativeAssetCallback assetCallback,
        NativeLogCallback logCallback);

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
    internal static extern void RequestCancelScan();

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
    internal static extern void ResetCancelScan();

    [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    internal static extern IntPtr GetScannerVersion();

    #endregion
}
