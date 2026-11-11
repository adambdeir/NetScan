#include "UdpDiscoveryHelper.h"

#include "ScanThrottle.h"

#include <WinSock2.h>
#include <WS2tcpip.h>

UdpProbeResponse UdpDiscoveryHelper::SendReceive(
    uint32_t ipAddressNbo,
    int port,
    const std::vector<unsigned char>& payload,
    int timeoutMs)
{
    UdpProbeResponse result;
    if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
    {
        return result;
    }

    SOCKET socketHandle = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (socketHandle == INVALID_SOCKET)
    {
        return result;
    }

    try
    {
        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo; // already network byte order; do not swap again
        address.sin_port = htons(static_cast<u_short>(port));

        int sent = sendto(
            socketHandle,
            reinterpret_cast<const char*>(payload.data()),
            static_cast<int>(payload.size()),
            0,
            reinterpret_cast<const sockaddr*>(&address),
            sizeof(address));

        if (sent == SOCKET_ERROR)
        {
            closesocket(socketHandle);
            return result;
        }

        fd_set readSet;
        FD_ZERO(&readSet);
        FD_SET(socketHandle, &readSet);

        timeval timeout{};
        timeout.tv_sec = timeoutMs / 1000;
        timeout.tv_usec = (timeoutMs % 1000) * 1000;

        if (select(0, &readSet, nullptr, nullptr, &timeout) > 0)
        {
            unsigned char buffer[4096]{};
            sockaddr_in fromAddress{};
            int fromLength = sizeof(fromAddress);

            int received = recvfrom(
                socketHandle,
                reinterpret_cast<char*>(buffer),
                static_cast<int>(sizeof(buffer)),
                0,
                reinterpret_cast<sockaddr*>(&fromAddress),
                &fromLength);

            if (received > 0)
            {
                result.responded = true;
                result.bytes.assign(buffer, buffer + received);

                char fromText[INET_ADDRSTRLEN]{};
                if (InetNtopA(AF_INET, &fromAddress.sin_addr, fromText, sizeof(fromText)) != nullptr)
                {
                    result.fromIp = fromText;
                }
            }
        }
    }
    catch (...)
    {
        // UDP discovery is best-effort. A failure here never fails the overall scan.
    }

    closesocket(socketHandle);
    return result;
}

UdpProbeResponse UdpDiscoveryHelper::SendReceiveText(
    uint32_t ipAddressNbo,
    int port,
    const std::string& payload,
    int timeoutMs)
{
    std::vector<unsigned char> bytes(payload.begin(), payload.end());
    return SendReceive(ipAddressNbo, port, bytes, timeoutMs);
}

std::string UdpDiscoveryHelper::ResponseAsText(const UdpProbeResponse& response)
{
    std::string text;
    text.reserve(response.bytes.size());
    for (unsigned char value : response.bytes)
    {
        text.push_back(static_cast<char>(value));
    }

    return text;
}
