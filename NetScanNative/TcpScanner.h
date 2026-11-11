#pragma once

#include "NetScanNative.h"

#include <WinSock2.h>
#include <atomic>
#include <cstdint>
#include <string>
#include <vector>

class TcpScanner
{
public:
    static NativePortResult ScanPort(uint32_t ipAddressNbo, int port, int timeoutMs, bool includeBanner);

    // Connects to every port at once and waits a single timeout window.
    // A serial loop would add one full timeout per closed or filtered port.
    // cancelRequested may be null. When it flips, remaining connects are abandoned.
    // timeoutRetries repeats only ports that timed out. Refused and open ports are not retried.
    static std::vector<NativePortResult> ScanPorts(
        uint32_t ipAddressNbo,
        const std::vector<int>& ports,
        int timeoutMs,
        bool includeBanner,
        const std::atomic<bool>* cancelRequested,
        int timeoutRetries = 0);

    static std::string GetServiceName(int port);

private:
    static std::vector<NativePortResult> ScanPortsOnce(
        uint32_t ipAddressNbo,
        const std::vector<int>& ports,
        int timeoutMs,
        bool includeBanner,
        const std::atomic<bool>* cancelRequested);
};
