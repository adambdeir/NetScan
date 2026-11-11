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

// Inclusive host-order span. The planner stores these intervals instead of expanding every address.
struct HostInterval
{
    uint32_t firstHostOrder = 0;
    uint32_t lastHostOrder = 0;
};

class IpRangeHelper
{
public:
    // Safety cap for one scan. Constant-memory generation makes a /12 practical; larger scopes are
    // rejected so an accidental huge target cannot run for days.
    static constexpr uint64_t MaxHostAddresses = 1048576;

    // Parses either an "IPv4/prefix" CIDR (e.g. 192.168.0.0/24) or an inclusive "startIP-endIP"
    // range (e.g. 172.16.1.0-172.16.11.255). The chosen format is auto-detected by the '-' separator.
    static ParsedIpRange ParseTargets(const std::string& targetSpec);

    // Retained for backwards compatibility; delegates to ParseTargets.
    static ParsedIpRange ParseCidrRange(const std::string& subnetCidr);

    static std::string ToString(uint32_t ipAddressNbo);
    static uint32_t HostOrderToNetworkOrder(uint32_t ipAddressHostOrder);

    // Parses one token: "IPv4", "IPv4/prefix", or "startIP-endIP".
    // skipNetworkAndBroadcast applies only to CIDR prefixes below /31 (scan includes).
    // Exclusions pass false so a /24 exclusion removes .0 and .255 as well.
    static bool TryParseHostInterval(
        const std::string& token,
        bool skipNetworkAndBroadcast,
        HostInterval& interval,
        std::string& errorMessage);
};
