#pragma once

#include <cstdint>
#include <string>
#include <vector>

struct ParsedIpRange
{
    bool isValid = false;
    std::string errorMessage;
    std::vector<uint32_t> hostAddressesNbo;
};

class IpRangeHelper
{
public:
    // Maximum number of host addresses a single scan may enumerate. This bounds memory and runtime
    // for large authorized ranges (a /16 is 65,534 usable hosts) and prevents accidental huge sweeps.
    static constexpr size_t MaxHostAddresses = 70000;

    // Parses either an "IPv4/prefix" CIDR (e.g. 192.168.0.0/24) or an inclusive "startIP-endIP"
    // range (e.g. 172.16.1.0-172.16.11.255). The chosen format is auto-detected by the '-' separator.
    static ParsedIpRange ParseTargets(const std::string& targetSpec);

    // Retained for backwards compatibility; delegates to ParseTargets.
    static ParsedIpRange ParseCidrRange(const std::string& subnetCidr);

    static std::string ToString(uint32_t ipAddressNbo);
    static uint32_t HostOrderToNetworkOrder(uint32_t ipAddressHostOrder);
};
