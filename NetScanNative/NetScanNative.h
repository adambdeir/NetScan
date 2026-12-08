#pragma once

#include <cstdint>

#ifdef NETSCANNATIVE_EXPORTS
#define NETSCAN_API extern "C" __declspec(dllexport)
#else
#define NETSCAN_API extern "C" __declspec(dllimport)
#endif

#pragma pack(push, 1)

enum NativePortState
{
    PORT_STATE_NOT_CHECKED = 0,
    PORT_STATE_OPEN = 1,
    PORT_STATE_CLOSED = 2,
    PORT_STATE_FILTERED = 3,
    PORT_STATE_TIMED_OUT = 4,
    PORT_STATE_ERROR = 5
};

enum NativeHostStatus
{
    HOST_STATUS_UNKNOWN = 0,
    HOST_STATUS_ALIVE = 1,
    HOST_STATUS_NO_RESPONSE = 2,
    HOST_STATUS_ERROR = 3
};

// IMPORTANT INTEROP CONTRACT:
//   * This struct is mirrored in C# at NetScan/Services/NativeScannerInterop.cs.
//   * If you change this struct, the C# StructLayout MUST change too, in the SAME field order.
//   * Keep Pack = 1 consistent on both sides (this header uses #pragma pack(push, 1) above).
struct NativeScanOptions
{
    char subnetCidr[64];
    int ports[32];
    int portCount;
    int tcpTimeoutMs;
    int icmpTimeoutMs;
    int snmpTimeoutMs;
    int maxWorkerThreads;
    int includeArp;
    int includeIcmp;
    int includeTcp;
    int includeBanners;
    int includeSnmp;

    // Deep Probe option flags. Keep this block in sync with the managed struct.
    int useDeepProbe;
    int useReverseDns;
    int useNetBios;
    int useMdns;
    int useLlmnR;
    int useSnmp;
    int useSsdp;
    int useWsDiscovery;
    int useHttpInspection;
    int useTlsCertificateInspection;
    int nameProbeTimeoutMs;
    int udpDiscoveryTimeoutMs;

    char snmpCommunity[64];

    // Scan-engine controls. Appended at the end so the earlier fields stay in the same order.
    int maxGlobalProbesPerSecond;
    int maxPer24ProbesPerSecond;
    int maxInFlightHosts;
    int connectRetries;
    int randomizeOrder;
    int randomSeed;
    int shardCount;
    int shardIndex;
    int useSynScan;

    char additionalTargets[512];
    char exclusions[512];
};

struct NativePortResult
{
    int port;
    int state;
    char serviceName[32];
    char banner[512];
};

// IMPORTANT INTEROP CONTRACT:
//   * This struct is mirrored in C# at NetScan/Services/NativeScannerInterop.cs.
//   * If you change this struct, the C# StructLayout MUST change too, in the SAME field order.
//   * Keep Pack = 1 consistent on both sides (this header uses #pragma pack(push, 1) above).
//   * Always null-terminate every char buffer before invoking the asset callback.
//   * Do not clear/zero these buffers after the callback returns until C# has marshaled them; the
//     callback is synchronous, so the engine simply lets the stack struct go out of scope.
struct NativeDiscoveredAsset
{
    uint32_t ipAddressNbo;
    int isAlive;
    int arpStatus;
    int icmpStatus;

    unsigned char macAddress[6];
    int macLength;
    char macText[18];

    char onlineStatus[64];
    char arpStatusText[64];
    char icmpStatusText[64];

    char hostName[256];
    char netBiosName[256];
    char resolvedName[256];
    char nameSource[64];

    char manufacturer[128];
    char manufacturerSource[64];
    char vendor[128];
    char model[128];
    char firmwareOrOs[128];

    char deviceType[64];

    int portCount;
    // Must match NativeScannerInterop NativePortResult SizeConst. Extra requested ports are truncated.
    NativePortResult ports[24];

    char lastResponseUtc[32];
    char notes[512];
    char discoveryNotes[1024];

    int icmpRoundTripMs;
    int ttl;
    char httpTitle[256];
    char httpServerHeader[256];
    char sshBanner[256];
    char snmpSysName[256];
    char snmpSysDescr[512];
    char snmpSysObjectId[128];
};

#pragma pack(pop)

typedef void (__stdcall *NativeProgressCallback)(int percentComplete, const char* message);
typedef void (__stdcall *NativeAssetCallback)(const NativeDiscoveredAsset* asset);
typedef void (__stdcall *NativeLogCallback)(const char* message);

NETSCAN_API int __stdcall StartNetworkScan(
    const NativeScanOptions* options,
    NativeProgressCallback progressCallback,
    NativeAssetCallback assetCallback,
    NativeLogCallback logCallback
);

NETSCAN_API void __stdcall RequestCancelScan();
NETSCAN_API void __stdcall ResetCancelScan();
NETSCAN_API const char* __stdcall GetScannerVersion();
