#include "ServiceProbeHelper.h"

#include "IpRangeHelper.h"
#include "ScanThrottle.h"

#include <WinSock2.h>
#include <WS2tcpip.h>
#include <algorithm>
#include <cctype>
#include <cstring>
#include <sstream>

namespace
{
    std::string ToLower(const std::string& value)
    {
        std::string lowered = value;
        std::transform(lowered.begin(), lowered.end(), lowered.begin(),
            [](unsigned char ch) { return static_cast<char>(std::tolower(ch)); });
        return lowered;
    }

    std::string Trim(const std::string& value)
    {
        size_t start = value.find_first_not_of(" \t\r\n");
        size_t end = value.find_last_not_of(" \t\r\n");
        if (start == std::string::npos)
        {
            return "";
        }

        return value.substr(start, end - start + 1);
    }

    // Connects with a bounded timeout using a non-blocking socket, then switches back to blocking.
    SOCKET ConnectWithTimeout(uint32_t ipAddressNbo, int port, int timeoutMs)
    {
        if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
        {
            return INVALID_SOCKET;
        }

        SOCKET socketHandle = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
        if (socketHandle == INVALID_SOCKET)
        {
            return INVALID_SOCKET;
        }

        u_long nonBlocking = 1;
        ioctlsocket(socketHandle, FIONBIO, &nonBlocking);

        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo;
        address.sin_port = htons(static_cast<u_short>(port));

        int connectResult = connect(socketHandle, reinterpret_cast<sockaddr*>(&address), sizeof(address));
        if (connectResult == 0)
        {
            u_long blocking = 0;
            ioctlsocket(socketHandle, FIONBIO, &blocking);
            return socketHandle;
        }

        int error = WSAGetLastError();
        if (error != WSAEWOULDBLOCK && error != WSAEINPROGRESS && error != WSAEINVAL)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        fd_set writeSet;
        FD_ZERO(&writeSet);
        FD_SET(socketHandle, &writeSet);

        timeval timeout{};
        timeout.tv_sec = timeoutMs / 1000;
        timeout.tv_usec = (timeoutMs % 1000) * 1000;

        if (select(0, nullptr, &writeSet, nullptr, &timeout) <= 0)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        int socketError = 0;
        int socketErrorLength = sizeof(socketError);
        getsockopt(socketHandle, SOL_SOCKET, SO_ERROR, reinterpret_cast<char*>(&socketError), &socketErrorLength);
        if (socketError != 0)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        u_long blocking = 0;
        ioctlsocket(socketHandle, FIONBIO, &blocking);
        return socketHandle;
    }

    std::string ReceiveResponse(SOCKET socketHandle, int timeoutMs)
    {
        DWORD receiveTimeout = static_cast<DWORD>(timeoutMs);
        setsockopt(socketHandle, SOL_SOCKET, SO_RCVTIMEO,
            reinterpret_cast<const char*>(&receiveTimeout), sizeof(receiveTimeout));

        std::string response;
        char buffer[2048];
        int totalReceived = 0;

        // Read a few chunks so the <title> in the body is captured, but stay bounded for speed.
        for (int reads = 0; reads < 4; ++reads)
        {
            int received = recv(socketHandle, buffer, static_cast<int>(sizeof(buffer)), 0);
            if (received <= 0)
            {
                break;
            }

            response.append(buffer, received);
            totalReceived += received;
            if (totalReceived > 16384)
            {
                break;
            }
        }

        return response;
    }

    std::string ExtractHeader(const std::string& response, const std::string& headerNameLower)
    {
        std::istringstream reader(response);
        std::string line;
        while (std::getline(reader, line))
        {
            std::string lowered = ToLower(line);
            if (lowered.rfind(headerNameLower, 0) == 0)
            {
                size_t colon = line.find(':');
                if (colon != std::string::npos)
                {
                    return Trim(line.substr(colon + 1));
                }
            }
        }

        return "";
    }

    std::string ExtractTitle(const std::string& response)
    {
        std::string lowered = ToLower(response);
        size_t openTag = lowered.find("<title");
        if (openTag == std::string::npos)
        {
            return "";
        }

        size_t openEnd = lowered.find('>', openTag);
        if (openEnd == std::string::npos)
        {
            return "";
        }

        size_t closeTag = lowered.find("</title>", openEnd);
        if (closeTag == std::string::npos)
        {
            return "";
        }

        std::string title = response.substr(openEnd + 1, closeTag - openEnd - 1);
        title = Trim(title);
        if (title.size() > 200)
        {
            title.resize(200);
        }

        return title;
    }
}

HttpInspectionResult ServiceProbeHelper::InspectHttp(uint32_t ipAddressNbo, int port, int timeoutMs)
{
    HttpInspectionResult result;

    SOCKET socketHandle = ConnectWithTimeout(ipAddressNbo, port, timeoutMs);
    if (socketHandle == INVALID_SOCKET)
    {
        return result;
    }

    try
    {
        std::string ipText = IpRangeHelper::ToString(ipAddressNbo);
        std::string request =
            "GET / HTTP/1.1\r\n"
            "Host: " + ipText + "\r\n"
            "User-Agent: NetScan/1.0\r\n"
            "Accept: */*\r\n"
            "Connection: close\r\n\r\n";

        if (send(socketHandle, request.c_str(), static_cast<int>(request.size()), 0) != SOCKET_ERROR)
        {
            std::string response = ReceiveResponse(socketHandle, timeoutMs);
            if (!response.empty())
            {
                result.responded = true;

                std::istringstream reader(response);
                std::getline(reader, result.statusLine);
                result.statusLine = Trim(result.statusLine);

                result.serverHeader = ExtractHeader(response, "server:");
                result.wwwAuthenticate = ExtractHeader(response, "www-authenticate:");
                result.location = ExtractHeader(response, "location:");
                result.title = ExtractTitle(response);
            }
        }
    }
    catch (...)
    {
        // HTTP inspection is optional enrichment.
    }

    closesocket(socketHandle);
    return result;
}

TlsCertificateResult ServiceProbeHelper::InspectTlsCertificate(
    uint32_t /*ipAddressNbo*/,
    int /*port*/,
    int /*timeoutMs*/)
{
    // TODO: Implement a first-pass TLS handshake using SChannel (AcquireCredentialsHandle /
    //       InitializeSecurityContext) with certificate trust validation DISABLED for discovery,
    //       then read the leaf certificate subject CN and SAN names via CertGetNameStringA.
    //       No credentials are ever sent and no login pages are scraped.
    //       Until then, port 443/8443 reachability is still reported via the TCP port state, and
    //       HTTPS identity falls back to OUI / other probes.
    TlsCertificateResult result;
    return result;
}
