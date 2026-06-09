#include "TcpScanner.h"

#include "BannerGrabber.h"

#include <WS2tcpip.h>
#include <algorithm>
#include <cstring>

namespace
{
    void CopyText(char* destination, size_t destinationSize, const std::string& value)
    {
        if (destination == nullptr || destinationSize == 0)
        {
            return;
        }

        std::string trimmed = value.substr(0, destinationSize - 1);
        std::memset(destination, 0, destinationSize);
        std::memcpy(destination, trimmed.c_str(), trimmed.size());
    }

    int MapConnectErrorToPortState(int socketError)
    {
        switch (socketError)
        {
        case 0:
            return PORT_STATE_OPEN;
        case WSAECONNREFUSED:
        case WSAECONNRESET:
            return PORT_STATE_CLOSED;
        case WSAETIMEDOUT:
            return PORT_STATE_TIMED_OUT;
        case WSAEHOSTUNREACH:
        case WSAENETUNREACH:
        case WSAEACCES:
            return PORT_STATE_FILTERED;
        default:
            return PORT_STATE_ERROR;
        }
    }
}

NativePortResult TcpScanner::ScanPort(uint32_t ipAddressNbo, int port, int timeoutMs, bool includeBanner)
{
    NativePortResult result{};
    result.port = port;
    result.state = PORT_STATE_NOT_CHECKED;
    CopyText(result.serviceName, sizeof(result.serviceName), GetServiceName(port));

    SOCKET connectedSocket = INVALID_SOCKET;
    int state = ConnectSocket(ipAddressNbo, port, timeoutMs, connectedSocket);
    result.state = state;

    if (state == PORT_STATE_OPEN && includeBanner)
    {
        std::string banner = BannerGrabber::Grab(ipAddressNbo, connectedSocket, port, timeoutMs);
        CopyText(result.banner, sizeof(result.banner), banner);
    }

    if (connectedSocket != INVALID_SOCKET)
    {
        closesocket(connectedSocket);
    }

    return result;
}

std::string TcpScanner::GetServiceName(int port)
{
    switch (port)
    {
    case 22: return "SSH";
    case 25: return "SMTP";
    case 53: return "DNS";
    case 80: return "HTTP";
    case 135: return "RPC";
    case 139: return "NetBIOS";
    case 443: return "HTTPS";
    case 445: return "SMB";
    case 554: return "RTSP";
    case 8080: return "HTTP-ALT";
    case 3389: return "RDP";
    default: return "TCP";
    }
}

int TcpScanner::ConnectSocket(uint32_t ipAddressNbo, int port, int timeoutMs, SOCKET& connectedSocket)
{
    connectedSocket = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
    if (connectedSocket == INVALID_SOCKET)
    {
        return PORT_STATE_ERROR;
    }

    u_long nonBlocking = 1;
    if (ioctlsocket(connectedSocket, FIONBIO, &nonBlocking) != 0)
    {
        closesocket(connectedSocket);
        connectedSocket = INVALID_SOCKET;
        return PORT_STATE_ERROR;
    }

    sockaddr_in address{};
    address.sin_family = AF_INET;
    address.sin_addr.s_addr = ipAddressNbo;
    address.sin_port = htons(static_cast<u_short>(port));

    int connectResult = connect(connectedSocket, reinterpret_cast<sockaddr*>(&address), sizeof(address));
    if (connectResult == 0)
    {
        u_long blocking = 0;
        ioctlsocket(connectedSocket, FIONBIO, &blocking);
        return PORT_STATE_OPEN;
    }

    int connectError = WSAGetLastError();
    if (connectError != WSAEWOULDBLOCK && connectError != WSAEINPROGRESS && connectError != WSAEINVAL)
    {
        int state = MapConnectErrorToPortState(connectError);
        closesocket(connectedSocket);
        connectedSocket = INVALID_SOCKET;
        return state;
    }

    fd_set writeSet;
    FD_ZERO(&writeSet);
    FD_SET(connectedSocket, &writeSet);

    fd_set errorSet;
    FD_ZERO(&errorSet);
    FD_SET(connectedSocket, &errorSet);

    timeval timeout{};
    timeout.tv_sec = timeoutMs / 1000;
    timeout.tv_usec = (timeoutMs % 1000) * 1000;

    int selectResult = select(0, nullptr, &writeSet, &errorSet, &timeout);
    if (selectResult == 0)
    {
        closesocket(connectedSocket);
        connectedSocket = INVALID_SOCKET;
        return PORT_STATE_TIMED_OUT;
    }

    if (selectResult == SOCKET_ERROR)
    {
        closesocket(connectedSocket);
        connectedSocket = INVALID_SOCKET;
        return PORT_STATE_ERROR;
    }

    int socketError = 0;
    int socketErrorLength = sizeof(socketError);
    getsockopt(connectedSocket, SOL_SOCKET, SO_ERROR, reinterpret_cast<char*>(&socketError), &socketErrorLength);

    int mappedState = MapConnectErrorToPortState(socketError);
    if (mappedState == PORT_STATE_OPEN)
    {
        u_long blocking = 0;
        ioctlsocket(connectedSocket, FIONBIO, &blocking);
        return PORT_STATE_OPEN;
    }

    closesocket(connectedSocket);
    connectedSocket = INVALID_SOCKET;

    return mappedState;
}
