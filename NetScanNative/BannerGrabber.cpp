#include "BannerGrabber.h"

#include "IpRangeHelper.h"

#include <algorithm>
#include <cctype>
#include <sstream>

std::string BannerGrabber::Grab(uint32_t ipAddressNbo, SOCKET connectedSocket, int port, int timeoutMs)
{
    if (connectedSocket == INVALID_SOCKET)
    {
        return "";
    }

    DWORD receiveTimeout = static_cast<DWORD>(timeoutMs);
    setsockopt(connectedSocket, SOL_SOCKET, SO_RCVTIMEO, reinterpret_cast<const char*>(&receiveTimeout), sizeof(receiveTimeout));
    setsockopt(connectedSocket, SOL_SOCKET, SO_SNDTIMEO, reinterpret_cast<const char*>(&receiveTimeout), sizeof(receiveTimeout));

    // Step 1: The TCP scanner has already confirmed the port is open.
    // Step 2: Only lightweight unauthenticated protocol banners are requested.
    // Step 3: The returned text is copied into the native result and marshaled to C# by callback.
    if (port == 22)
    {
        return GrabSsh(connectedSocket);
    }

    if (port == 554)
    {
        return GrabRtsp(ipAddressNbo, connectedSocket);
    }

    switch (port)
    {
    case 21:
    case 23:
    case 25:
    case 53:
    case 135:
    case 139:
    case 445:
    case 3389:
        return "";
    default:
        break;
    }

    // Any remaining open TCP port may be a web UI. A non-HTTP reply is ignored.
    std::string httpBanner = GrabHttp(ipAddressNbo, connectedSocket, port);
    if (!httpBanner.empty())
    {
        return httpBanner;
    }

    if (port == 443 || port == 8443)
    {
        return "HTTPS open";
    }

    return "";
}

std::string BannerGrabber::GrabSsh(SOCKET connectedSocket)
{
    std::string banner = ReceiveText(connectedSocket);
    if (banner.rfind("SSH-", 0) == 0)
    {
        return banner;
    }

    return "";
}

std::string BannerGrabber::GrabHttp(uint32_t ipAddressNbo, SOCKET connectedSocket, int)
{
    std::string ipText = IpRangeHelper::ToString(ipAddressNbo);
    std::string request = "GET / HTTP/1.1\r\nHost: " + ipText + "\r\nConnection: close\r\n\r\n";
    if (send(connectedSocket, request.c_str(), static_cast<int>(request.size()), 0) == SOCKET_ERROR)
    {
        return "";
    }

    return ExtractHttpSummary(ReceiveText(connectedSocket));
}

std::string BannerGrabber::GrabRtsp(uint32_t ipAddressNbo, SOCKET connectedSocket)
{
    std::string ipText = IpRangeHelper::ToString(ipAddressNbo);
    std::string request = "OPTIONS rtsp://" + ipText + "/ RTSP/1.0\r\nCSeq: 1\r\n\r\n";
    if (send(connectedSocket, request.c_str(), static_cast<int>(request.size()), 0) == SOCKET_ERROR)
    {
        return "";
    }

    return ExtractHttpSummary(ReceiveText(connectedSocket));
}

std::string BannerGrabber::ReceiveText(SOCKET connectedSocket)
{
    char buffer[2048]{};
    int received = recv(connectedSocket, buffer, static_cast<int>(sizeof(buffer) - 1), 0);
    if (received <= 0)
    {
        return "";
    }

    buffer[received] = '\0';
    std::string text(buffer);
    text.erase(std::remove(text.begin(), text.end(), '\r'), text.end());
    return text.substr(0, 500);
}

std::string BannerGrabber::ExtractHttpSummary(const std::string& response)
{
    if (response.empty())
    {
        return "";
    }

    std::istringstream reader(response);
    std::string line;
    std::string statusLine;
    std::string serverLine;

    if (!std::getline(reader, statusLine))
    {
        return "";
    }

    std::string loweredStatus = statusLine;
    std::transform(loweredStatus.begin(), loweredStatus.end(), loweredStatus.begin(),
        [](unsigned char value) { return static_cast<char>(std::tolower(value)); });
    if (loweredStatus.find("http/") == std::string::npos)
    {
        return "";
    }

    while (std::getline(reader, line))
    {
        std::string lowered = line;
        std::transform(lowered.begin(), lowered.end(), lowered.begin(),
            [](unsigned char value) { return static_cast<char>(std::tolower(value)); });

        if (lowered.rfind("server:", 0) == 0)
        {
            serverLine = line;
            break;
        }
    }

    if (!serverLine.empty())
    {
        return statusLine + " | " + serverLine;
    }

    return statusLine.substr(0, 500);
}
