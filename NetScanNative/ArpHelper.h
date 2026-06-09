#pragma once

#include <cstdint>
#include <string>

struct ArpResult
{
    bool succeeded = false;
    unsigned char macAddress[6]{};
    int macLength = 0;
    std::string macText;
    std::string errorMessage;
};

class ArpHelper
{
public:
    static ArpResult Probe(uint32_t ipAddressNbo);
    static std::string FormatMacAddress(const unsigned char* macAddress, int macLength);
};
