#pragma once

#include <WinSock2.h>
#include <cstdint>
#include <string>

class BannerGrabber
{
public:
    static std::string Grab(uint32_t ipAddressNbo, SOCKET connectedSocket, int port, int timeoutMs);

private:
    static std::string GrabSsh(SOCKET connectedSocket);
    static std::string GrabHttp(uint32_t ipAddressNbo, SOCKET connectedSocket, int port);
    static std::string GrabRtsp(uint32_t ipAddressNbo, SOCKET connectedSocket);
    static std::string ReceiveText(SOCKET connectedSocket);
    static std::string ExtractHttpSummary(const std::string& response);
};
