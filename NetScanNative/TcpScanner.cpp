#include "TcpScanner.h"

#include "BannerGrabber.h"
#include "ScanThrottle.h"

#include <WS2tcpip.h>
#include <algorithm>
#include <chrono>
#include <cstring>
#include <thread>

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
    std::vector<NativePortResult> results = ScanPorts(ipAddressNbo, std::vector<int>{ port }, timeoutMs, includeBanner, nullptr);
    if (results.empty())
    {
        NativePortResult empty{};
        empty.port = port;
        empty.state = PORT_STATE_ERROR;
        CopyText(empty.serviceName, sizeof(empty.serviceName), GetServiceName(port));
        return empty;
    }

    return results.front();
}

std::vector<NativePortResult> TcpScanner::ScanPorts(
    uint32_t ipAddressNbo,
    const std::vector<int>& ports,
    int timeoutMs,
    bool includeBanner,
    const std::atomic<bool>* cancelRequested,
    int timeoutRetries)
{
    std::vector<NativePortResult> results = ScanPortsOnce(ipAddressNbo, ports, timeoutMs, includeBanner, cancelRequested);
    int retriesLeft = std::max(0, timeoutRetries);

    while (retriesLeft-- > 0)
    {
        if (cancelRequested != nullptr && cancelRequested->load())
        {
            break;
        }

        std::vector<int> again;
        for (const NativePortResult& result : results)
        {
            if (result.state == PORT_STATE_TIMED_OUT)
            {
                again.push_back(result.port);
            }
        }

        if (again.empty())
        {
            break;
        }

        std::vector<NativePortResult> second = ScanPortsOnce(ipAddressNbo, again, timeoutMs, includeBanner, cancelRequested);
        for (const NativePortResult& updated : second)
        {
            for (NativePortResult& existing : results)
            {
                if (existing.port == updated.port)
                {
                    existing = updated;
                    break;
                }
            }
        }
    }

    for (const NativePortResult& result : results)
    {
        if (result.state == PORT_STATE_OPEN || result.state == PORT_STATE_CLOSED)
        {
            ScanThrottle::Instance().RecordConnectResult(false);
        }
        else if (result.state == PORT_STATE_TIMED_OUT)
        {
            ScanThrottle::Instance().RecordConnectResult(true);
        }
    }

    return results;
}

std::vector<NativePortResult> TcpScanner::ScanPortsOnce(
    uint32_t ipAddressNbo,
    const std::vector<int>& ports,
    int timeoutMs,
    bool includeBanner,
    const std::atomic<bool>* cancelRequested)
{
    // One in-flight connect per requested port. The select loop below waits on all of them
    // together, so a dead host costs one timeout instead of (port count * timeout).
    struct PortWork
    {
        NativePortResult result{};
        SOCKET socket = INVALID_SOCKET;
        bool waiting = false;
    };

    std::vector<PortWork> work;
    work.reserve(ports.size());

    auto cancelled = [&]()
    {
        return cancelRequested != nullptr && cancelRequested->load();
    };

    for (int port : ports)
    {
        PortWork item;
        item.result.port = port;
        item.result.state = PORT_STATE_NOT_CHECKED;
        CopyText(item.result.serviceName, sizeof(item.result.serviceName), GetServiceName(port));

        if (cancelled())
        {
            work.push_back(item);
            continue;
        }

        if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
        {
            item.result.state = PORT_STATE_NOT_CHECKED;
            work.push_back(item);
            continue;
        }

        item.socket = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
        if (item.socket == INVALID_SOCKET)
        {
            item.result.state = PORT_STATE_ERROR;
            work.push_back(item);
            continue;
        }

        u_long nonBlocking = 1;
        if (ioctlsocket(item.socket, FIONBIO, &nonBlocking) != 0)
        {
            closesocket(item.socket);
            item.socket = INVALID_SOCKET;
            item.result.state = PORT_STATE_ERROR;
            work.push_back(item);
            continue;
        }

        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo;
        address.sin_port = htons(static_cast<u_short>(port));

        int connectResult = connect(item.socket, reinterpret_cast<sockaddr*>(&address), sizeof(address));
        if (connectResult == 0)
        {
            u_long blocking = 0;
            ioctlsocket(item.socket, FIONBIO, &blocking);
            item.result.state = PORT_STATE_OPEN;
            work.push_back(item);
            continue;
        }

        int connectError = WSAGetLastError();
        if (connectError != WSAEWOULDBLOCK && connectError != WSAEINPROGRESS && connectError != WSAEINVAL)
        {
            item.result.state = MapConnectErrorToPortState(connectError);
            closesocket(item.socket);
            item.socket = INVALID_SOCKET;
            work.push_back(item);
            continue;
        }

        item.waiting = true;
        item.result.state = PORT_STATE_TIMED_OUT;
        work.push_back(item);
    }

    const int boundedTimeout = std::max(100, timeoutMs);
    const auto deadline = std::chrono::steady_clock::now() + std::chrono::milliseconds(boundedTimeout);

    auto anyWaiting = [&]()
    {
        for (const PortWork& item : work)
        {
            if (item.waiting)
            {
                return true;
            }
        }

        return false;
    };

    auto abandonWaiting = [&](int state)
    {
        for (PortWork& item : work)
        {
            if (!item.waiting)
            {
                continue;
            }

            item.waiting = false;
            item.result.state = state;
            if (item.socket != INVALID_SOCKET)
            {
                closesocket(item.socket);
                item.socket = INVALID_SOCKET;
            }
        }
    };

    while (anyWaiting())
    {
        if (cancelled())
        {
            abandonWaiting(PORT_STATE_NOT_CHECKED);
            break;
        }

        auto now = std::chrono::steady_clock::now();
        if (now >= deadline)
        {
            abandonWaiting(PORT_STATE_TIMED_OUT);
            break;
        }

        int remainingMs = static_cast<int>(std::chrono::duration_cast<std::chrono::milliseconds>(deadline - now).count());
        // Short slices so a cancel request is noticed without waiting out the full connect timeout.
        int sliceMs = std::min(remainingMs, 200);
        if (sliceMs < 1)
        {
            sliceMs = 1;
        }

        fd_set writeSet;
        fd_set errorSet;
        FD_ZERO(&writeSet);
        FD_ZERO(&errorSet);

        int waitingCount = 0;
        for (const PortWork& item : work)
        {
            if (!item.waiting || item.socket == INVALID_SOCKET)
            {
                continue;
            }

            // Windows fd_set holds 64 sockets. The engine never asks for more than 16 ports.
            if (waitingCount >= FD_SETSIZE)
            {
                break;
            }

            FD_SET(item.socket, &writeSet);
            FD_SET(item.socket, &errorSet);
            ++waitingCount;
        }

        if (waitingCount == 0)
        {
            break;
        }

        timeval timeout{};
        timeout.tv_sec = sliceMs / 1000;
        timeout.tv_usec = (sliceMs % 1000) * 1000;

        int selectResult = select(0, nullptr, &writeSet, &errorSet, &timeout);
        if (selectResult == 0)
        {
            continue;
        }

        if (selectResult == SOCKET_ERROR)
        {
            abandonWaiting(PORT_STATE_ERROR);
            break;
        }

        for (PortWork& item : work)
        {
            if (!item.waiting || item.socket == INVALID_SOCKET)
            {
                continue;
            }

            bool writable = FD_ISSET(item.socket, &writeSet) != 0;
            bool errored = FD_ISSET(item.socket, &errorSet) != 0;
            if (!writable && !errored)
            {
                continue;
            }

            int socketError = 0;
            int socketErrorLength = sizeof(socketError);
            getsockopt(item.socket, SOL_SOCKET, SO_ERROR, reinterpret_cast<char*>(&socketError), &socketErrorLength);

            int mappedState = MapConnectErrorToPortState(socketError);
            item.waiting = false;
            item.result.state = mappedState;

            if (mappedState == PORT_STATE_OPEN)
            {
                u_long blocking = 0;
                ioctlsocket(item.socket, FIONBIO, &blocking);
            }
            else
            {
                closesocket(item.socket);
                item.socket = INVALID_SOCKET;
            }
        }
    }

    // Banner reads only happen on ports that actually accepted the connection.
    // Each open socket is read on its own thread so one slow banner cannot stall the others.
    if (includeBanner)
    {
        std::vector<std::thread> bannerThreads;
        for (PortWork& item : work)
        {
            if (item.result.state != PORT_STATE_OPEN || item.socket == INVALID_SOCKET)
            {
                continue;
            }

            bannerThreads.emplace_back([&item, ipAddressNbo, timeoutMs]()
            {
                std::string banner = BannerGrabber::Grab(ipAddressNbo, item.socket, item.result.port, timeoutMs);
                CopyText(item.result.banner, sizeof(item.result.banner), banner);
            });
        }

        for (std::thread& bannerThread : bannerThreads)
        {
            if (bannerThread.joinable())
            {
                bannerThread.join();
            }
        }
    }

    std::vector<NativePortResult> results;
    results.reserve(work.size());
    for (PortWork& item : work)
    {
        if (item.socket != INVALID_SOCKET)
        {
            closesocket(item.socket);
            item.socket = INVALID_SOCKET;
        }

        results.push_back(item.result);
    }

    return results;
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
    case 3000: return "HTTP";
    case 5000: return "HTTP";
    case 5004: return "HTTP";
    case 8000: return "HTTP";
    case 8008: return "HTTP";
    case 8080: return "HTTP-ALT";
    case 8081: return "HTTP";
    case 8443: return "HTTPS";
    case 8888: return "HTTP";
    case 9000: return "HTTP";
    case 9090: return "HTTP";
    case 3389: return "RDP";
    default: return "TCP";
    }
}

