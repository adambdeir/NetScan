#include "ArpHelper.h"

#include <WinSock2.h>
#include <Windows.h>
#include <Iphlpapi.h>
#include <iomanip>
#include <sstream>

ArpResult ArpHelper::Probe(uint32_t ipAddressNbo)
{
    ArpResult result;

    try
    {
        // SendARP is useful only for the local Layer 2 broadcast segment. A failure here does
        // not prove the host is down, so the engine continues with ICMP and TCP checks.
        ULONG macBuffer[2]{};
        ULONG macLength = 6;
        DWORD sendResult = SendARP(ipAddressNbo, 0, macBuffer, &macLength);

        if (sendResult == NO_ERROR && macLength > 0 && macLength <= 6)
        {
            result.succeeded = true;
            result.macLength = static_cast<int>(macLength);
            unsigned char* macBytes = reinterpret_cast<unsigned char*>(macBuffer);

            for (int index = 0; index < result.macLength; ++index)
            {
                result.macAddress[index] = macBytes[index];
            }

            result.macText = FormatMacAddress(result.macAddress, result.macLength);
            return result;
        }

        result.errorMessage = "ARP did not return a MAC address.";
    }
    catch (...)
    {
        result.errorMessage = "ARP probe failed with an unknown native error.";
    }

    return result;
}

std::string ArpHelper::FormatMacAddress(const unsigned char* macAddress, int macLength)
{
    if (macAddress == nullptr || macLength <= 0)
    {
        return "";
    }

    std::ostringstream stream;
    for (int index = 0; index < macLength; ++index)
    {
        if (index > 0)
        {
            stream << "-";
        }

        stream << std::uppercase << std::hex << std::setw(2) << std::setfill('0')
               << static_cast<int>(macAddress[index]);
    }

    return stream.str();
}
