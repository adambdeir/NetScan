#pragma once

#include <atomic>
#include <cstdint>

// Process-wide pacing for one scan.
// A global token bucket caps total probes per second. A second bucket per /24 stops one subnet
// from absorbing the whole budget. In-flight host slots cap how many hosts are scanned at once.
// The global rate eases off only after the scan has already seen live answers and then starts
// timing out, which is treated as congestion rather than an empty subnet.
class ScanThrottle
{
public:
    static ScanThrottle& Instance();

    void Configure(int globalProbesPerSecond, int per24ProbesPerSecond, int maxInFlightHosts, std::atomic<bool>* cancel);
    void Reset();

    // Blocks until one probe token is available, or returns false when the scan is cancelled.
    bool AcquireProbe(uint32_t ipAddressNbo);

    // True when an in-flight host slot was taken. False means the scan was cancelled.
    bool AcquireHostSlot();
    void ReleaseHostSlot();

    // timedOut false means the peer answered (open or RST). Empty-subnet timeouts do not cut the rate
    // until the scan has already observed answers and the recent window turns mostly into timeouts.
    void RecordConnectResult(bool timedOut);

    uint64_t ProbeCount() const;
    int CurrentGlobalRate() const;

private:
    ScanThrottle() = default;
};
