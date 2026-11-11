#pragma once

#include <cstdint>
#include <string>

struct IcmpProbeResult
{
    bool succeeded = false;
    unsigned long roundTripTimeMs = 0;
    unsigned long ttl = 0;
    std::string errorMessage;
};

class IcmpHelper
{
public:
    static IcmpProbeResult Probe(uint32_t ipAddressNbo, int timeoutMs);
};
