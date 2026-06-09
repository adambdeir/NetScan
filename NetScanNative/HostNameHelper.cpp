#include "HostNameHelper.h"

#include <WinSock2.h>
#include <WS2tcpip.h>

std::string HostNameHelper::ResolveReverseDnsName(uint32_t ipAddressNbo)
{
    try
    {
        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo;

        char hostName[NI_MAXHOST]{};
        int result = getnameinfo(
            reinterpret_cast<sockaddr*>(&address),
            sizeof(address),
            hostName,
            static_cast<DWORD>(sizeof(hostName)),
            nullptr,
            0,
            NI_NAMEREQD);

        if (result != 0)
        {
            return "";
        }

        return std::string(hostName);
    }
    catch (...)
    {
        // Reverse DNS is optional enrichment. Failure should not affect scan results.
        return "";
    }
}
