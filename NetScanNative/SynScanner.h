#pragma once

#include "NetScanNative.h"

#include <atomic>
#include <cstdint>
#include <vector>

// Half-open SYN probe for hosts that allow raw TCP. The source address is always this PC's real
// interface address. There is no spoofing, fragmentation, or decoy traffic. If Windows rejects raw
// TCP (common without an elevated process), ScanPorts reports the engine unavailable and the caller
// keeps the existing connect scan.
struct SynScanOutcome
{
    bool available = false;
    std::vector<NativePortResult> results;
};

class SynScanner
{
public:
    static SynScanOutcome ScanPorts(
        uint32_t ipAddressNbo,
        const std::vector<int>& ports,
        int timeoutMs,
        int timeoutRetries,
        const std::atomic<bool>* cancelRequested);

    static void Shutdown();
};
