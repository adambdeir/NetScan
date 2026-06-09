#pragma once

#include <cstdint>
#include <string>
#include <vector>

// Result of one unicast UDP probe/response exchange.
struct UdpProbeResponse
{
    bool responded = false;
    std::vector<unsigned char> bytes; // raw response payload
    std::string fromIp;               // responder address (usually the target)
};

// Low-level helper for the unauthenticated UDP discovery protocols used by the Deep Probe engine.
// All probes are unicast to the target host (no subnet broadcast/multicast flooding) and use a
// bounded receive timeout so a silent host never blocks the scan.
class UdpDiscoveryHelper
{
public:
    // Sends payload to ipAddressNbo:port and waits up to timeoutMs for a single datagram reply.
    static UdpProbeResponse SendReceive(
        uint32_t ipAddressNbo,
        int port,
        const std::vector<unsigned char>& payload,
        int timeoutMs);

    // Text convenience wrapper for ASCII protocols such as SSDP and WS-Discovery.
    static UdpProbeResponse SendReceiveText(
        uint32_t ipAddressNbo,
        int port,
        const std::string& payload,
        int timeoutMs);

    // Returns the response payload interpreted as a printable string (used for SSDP/WSD headers).
    static std::string ResponseAsText(const UdpProbeResponse& response);
};
