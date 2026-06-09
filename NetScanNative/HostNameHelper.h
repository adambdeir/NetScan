#pragma once

#include <cstdint>
#include <string>

class HostNameHelper
{
public:
    static std::string ResolveReverseDnsName(uint32_t ipAddressNbo);
};
