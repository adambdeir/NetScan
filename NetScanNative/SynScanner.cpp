#include "SynScanner.h"

#include "NativeLogger.h"
#include "ScanThrottle.h"
#include "TcpScanner.h"

#include <WinSock2.h>
#include <WS2tcpip.h>
#include <mstcpip.h>
#include <Windows.h>
#include <Iphlpapi.h>

#include <algorithm>
#include <chrono>
#include <condition_variable>
#include <cstring>
#include <mutex>
#include <thread>
#include <unordered_map>
#include <vector>

namespace
{
    enum class EngineState
    {
        Untried,
        Ready,
        Failed
    };

    struct ProbeKey
    {
        uint32_t remoteIpNbo = 0;
        uint16_t remotePort = 0;
        uint16_t localPort = 0;

        bool operator==(const ProbeKey& other) const
        {
            return remoteIpNbo == other.remoteIpNbo && remotePort == other.remotePort && localPort == other.localPort;
        }
    };

    struct ProbeKeyHash
    {
        size_t operator()(const ProbeKey& key) const
        {
            uint64_t mixed = (static_cast<uint64_t>(key.remoteIpNbo) << 32) ^
                (static_cast<uint64_t>(key.localPort) << 16) ^ key.remotePort;
            return std::hash<uint64_t>{}(mixed);
        }
    };

    struct ProbeWait
    {
        int state = PORT_STATE_TIMED_OUT;
        bool done = false;
    };

    struct Engine
    {
        std::mutex mutex;
        std::condition_variable changed;
        EngineState state = EngineState::Untried;
        SOCKET sendSocket = INVALID_SOCKET;
        SOCKET recvSocket = INVALID_SOCKET;
        uint32_t localIpNbo = 0;
        std::atomic<bool> stop{ false };
        std::atomic<uint16_t> nextPort{ 40000 };
        std::thread receiver;
        std::unordered_map<ProbeKey, ProbeWait, ProbeKeyHash> waits;
        bool loggedFailure = false;
    };

    Engine& GetEngine()
    {
        static Engine engine;
        return engine;
    }

#pragma pack(push, 1)
    struct Ipv4Header
    {
        uint8_t verIhl = 0x45;
        uint8_t tos = 0;
        uint16_t totalLength = 0;
        uint16_t identification = 0;
        uint16_t flagsOffset = 0;
        uint8_t ttl = 64;
        uint8_t protocol = IPPROTO_TCP;
        uint16_t checksum = 0;
        uint32_t source = 0;
        uint32_t destination = 0;
    };

    struct TcpHeader
    {
        uint16_t sourcePort = 0;
        uint16_t destinationPort = 0;
        uint32_t sequence = 0;
        uint32_t acknowledgment = 0;
        uint8_t dataOffset = 0x50;
        uint8_t flags = 0x02;
        uint16_t window = 0;
        uint16_t checksum = 0;
        uint16_t urgent = 0;
    };
#pragma pack(pop)

    uint16_t InternetChecksum(const uint8_t* data, size_t length)
    {
        uint32_t sum = 0;
        size_t index = 0;
        for (; index + 1 < length; index += 2)
        {
            sum += (static_cast<uint32_t>(data[index]) << 8) | data[index + 1];
        }

        if (index < length)
        {
            sum += static_cast<uint32_t>(data[index]) << 8;
        }

        while ((sum >> 16) != 0)
        {
            sum = (sum & 0xFFFFu) + (sum >> 16);
        }

        return static_cast<uint16_t>(~sum);
    }

    uint16_t TcpChecksum(const Ipv4Header& ip, const TcpHeader& tcp)
    {
        uint8_t pseudo[12]{};
        std::memcpy(pseudo, &ip.source, 4);
        std::memcpy(pseudo + 4, &ip.destination, 4);
        pseudo[8] = 0;
        pseudo[9] = IPPROTO_TCP;
        uint16_t tcpLength = htons(sizeof(TcpHeader));
        std::memcpy(pseudo + 10, &tcpLength, 2);

        uint8_t block[12 + sizeof(TcpHeader)]{};
        std::memcpy(block, pseudo, sizeof(pseudo));
        std::memcpy(block + sizeof(pseudo), &tcp, sizeof(tcp));
        return htons(InternetChecksum(block, sizeof(block)));
    }

    bool FindLocalIpv4(uint32_t& localIpNbo)
    {
        ULONG bufferSize = 15 * 1024;
        std::vector<unsigned char> buffer(bufferSize);
        ULONG flags = GAA_FLAG_SKIP_ANYCAST | GAA_FLAG_SKIP_MULTICAST | GAA_FLAG_SKIP_DNS_SERVER;
        ULONG result = GetAdaptersAddresses(AF_INET, flags, nullptr, reinterpret_cast<IP_ADAPTER_ADDRESSES*>(buffer.data()), &bufferSize);
        if (result == ERROR_BUFFER_OVERFLOW)
        {
            buffer.resize(bufferSize);
            result = GetAdaptersAddresses(AF_INET, flags, nullptr, reinterpret_cast<IP_ADAPTER_ADDRESSES*>(buffer.data()), &bufferSize);
        }

        if (result != NO_ERROR)
        {
            return false;
        }

        for (auto* adapter = reinterpret_cast<IP_ADAPTER_ADDRESSES*>(buffer.data()); adapter != nullptr; adapter = adapter->Next)
        {
            if (adapter->OperStatus != IfOperStatusUp || adapter->IfType == IF_TYPE_SOFTWARE_LOOPBACK)
            {
                continue;
            }

            for (auto* unicast = adapter->FirstUnicastAddress; unicast != nullptr; unicast = unicast->Next)
            {
                if (unicast->Address.lpSockaddr == nullptr || unicast->Address.lpSockaddr->sa_family != AF_INET)
                {
                    continue;
                }

                auto* ipv4 = reinterpret_cast<sockaddr_in*>(unicast->Address.lpSockaddr);
                if (ipv4->sin_addr.s_addr == htonl(INADDR_LOOPBACK))
                {
                    continue;
                }

                localIpNbo = ipv4->sin_addr.s_addr;
                return true;
            }
        }

        return false;
    }

    void ReceiverLoop()
    {
        Engine& engine = GetEngine();
        unsigned char buffer[65536];

        while (!engine.stop.load())
        {
            int received = recv(engine.recvSocket, reinterpret_cast<char*>(buffer), sizeof(buffer), 0);
            if (received < static_cast<int>(sizeof(Ipv4Header)))
            {
                if (engine.stop.load())
                {
                    break;
                }

                continue;
            }

            const auto* ip = reinterpret_cast<const Ipv4Header*>(buffer);
            int headerLength = (ip->verIhl & 0x0F) * 4;
            if (headerLength < 20 || received < headerLength + static_cast<int>(sizeof(TcpHeader)))
            {
                continue;
            }

            if (ip->protocol != IPPROTO_TCP || ip->destination != engine.localIpNbo)
            {
                continue;
            }

            const auto* tcp = reinterpret_cast<const TcpHeader*>(buffer + headerLength);
            uint8_t flags = tcp->flags;
            int state = PORT_STATE_NOT_CHECKED;
            if ((flags & 0x04) != 0)
            {
                state = PORT_STATE_CLOSED;
            }
            else if ((flags & 0x12) == 0x12)
            {
                state = PORT_STATE_OPEN;
            }
            else
            {
                continue;
            }

            ProbeKey key{};
            key.remoteIpNbo = ip->source;
            key.remotePort = ntohs(tcp->sourcePort);
            key.localPort = ntohs(tcp->destinationPort);

            {
                std::lock_guard<std::mutex> lock(engine.mutex);
                auto found = engine.waits.find(key);
                if (found == engine.waits.end() || found->second.done)
                {
                    continue;
                }

                found->second.done = true;
                found->second.state = state;
            }

            engine.changed.notify_all();
        }
    }

    bool EnsureReady()
    {
        Engine& engine = GetEngine();
        std::lock_guard<std::mutex> lock(engine.mutex);
        if (engine.state == EngineState::Ready)
        {
            return true;
        }

        if (engine.state == EngineState::Failed)
        {
            return false;
        }

        uint32_t localIp = 0;
        if (!FindLocalIpv4(localIp))
        {
            engine.state = EngineState::Failed;
            NativeLogger::Warning("Raw SYN scan unavailable. No local IPv4 interface was found. Connect scan will be used.");
            return false;
        }

        SOCKET sendSocket = socket(AF_INET, SOCK_RAW, IPPROTO_IP);
        SOCKET recvSocket = socket(AF_INET, SOCK_RAW, IPPROTO_IP);
        if (sendSocket == INVALID_SOCKET || recvSocket == INVALID_SOCKET)
        {
            if (sendSocket != INVALID_SOCKET) closesocket(sendSocket);
            if (recvSocket != INVALID_SOCKET) closesocket(recvSocket);
            engine.state = EngineState::Failed;
            NativeLogger::Warning("Raw SYN scan unavailable. Raw sockets could not be opened. Connect scan will be used.");
            return false;
        }

        int headerIncluded = 1;
        if (setsockopt(sendSocket, IPPROTO_IP, IP_HDRINCL, reinterpret_cast<char*>(&headerIncluded), sizeof(headerIncluded)) != 0)
        {
            closesocket(sendSocket);
            closesocket(recvSocket);
            engine.state = EngineState::Failed;
            NativeLogger::Warning("Raw SYN scan unavailable. IP_HDRINCL was rejected. Connect scan will be used.");
            return false;
        }

        sockaddr_in local{};
        local.sin_family = AF_INET;
        local.sin_addr.s_addr = localIp;
        if (bind(recvSocket, reinterpret_cast<sockaddr*>(&local), sizeof(local)) != 0 ||
            bind(sendSocket, reinterpret_cast<sockaddr*>(&local), sizeof(local)) != 0)
        {
            closesocket(sendSocket);
            closesocket(recvSocket);
            engine.state = EngineState::Failed;
            NativeLogger::Warning("Raw SYN scan unavailable. The local interface could not be bound. Connect scan will be used.");
            return false;
        }

        DWORD mode = RCVALL_ON;
        DWORD bytesReturned = 0;
        if (WSAIoctl(recvSocket, SIO_RCVALL, &mode, sizeof(mode), nullptr, 0, &bytesReturned, nullptr, nullptr) != 0)
        {
            closesocket(sendSocket);
            closesocket(recvSocket);
            engine.state = EngineState::Failed;
            NativeLogger::Warning("Raw SYN scan unavailable. Packet capture requires Administrator. Connect scan will be used.");
            return false;
        }

        engine.localIpNbo = localIp;
        engine.sendSocket = sendSocket;
        engine.recvSocket = recvSocket;
        engine.stop.store(false);
        engine.state = EngineState::Ready;
        engine.receiver = std::thread(ReceiverLoop);
        NativeLogger::Info("Raw SYN scanner is using the local IPv4 interface. Source addresses are not spoofed.");
        return true;
    }

    bool SendSyn(uint32_t remoteIpNbo, uint16_t remotePort, uint16_t localPort)
    {
        Engine& engine = GetEngine();
        Ipv4Header ip{};
        ip.verIhl = 0x45;
        ip.totalLength = static_cast<uint16_t>(sizeof(Ipv4Header) + sizeof(TcpHeader));
        ip.identification = htons(static_cast<uint16_t>(localPort));
        ip.ttl = 64;
        ip.protocol = IPPROTO_TCP;
        ip.source = engine.localIpNbo;
        ip.destination = remoteIpNbo;

        TcpHeader tcp{};
        tcp.sourcePort = htons(localPort);
        tcp.destinationPort = htons(remotePort);
        tcp.sequence = htonl(0x4E530000u ^ (static_cast<uint32_t>(localPort) << 16) ^ remotePort);
        tcp.dataOffset = 0x50;
        tcp.flags = 0x02;
        tcp.window = htons(1024);
        tcp.checksum = TcpChecksum(ip, tcp);

        unsigned char packet[sizeof(Ipv4Header) + sizeof(TcpHeader)]{};
        std::memcpy(packet, &ip, sizeof(ip));
        std::memcpy(packet + sizeof(ip), &tcp, sizeof(tcp));

        sockaddr_in destination{};
        destination.sin_family = AF_INET;
        destination.sin_addr.s_addr = remoteIpNbo;

        bool blocked = false;
        int sent = SOCKET_ERROR;
        {
            // The receiver also takes this mutex, so the send itself stays inside the lock only long
            // enough to use the socket. Failure is recorded here instead of re-locking.
            std::lock_guard<std::mutex> lock(engine.mutex);
            if (engine.state != EngineState::Ready || engine.sendSocket == INVALID_SOCKET)
            {
                return false;
            }

            sent = sendto(
                engine.sendSocket,
                reinterpret_cast<char*>(packet),
                static_cast<int>(sizeof(packet)),
                0,
                reinterpret_cast<sockaddr*>(&destination),
                sizeof(destination));

            if (sent == SOCKET_ERROR)
            {
                int error = WSAGetLastError();
                if (error == WSAEACCES || error == WSAEINVAL || error == WSAEOPNOTSUPP)
                {
                    engine.state = EngineState::Failed;
                    blocked = !engine.loggedFailure;
                    engine.loggedFailure = true;
                }
            }
        }

        if (blocked)
        {
            NativeLogger::Warning("Raw SYN send was blocked by Windows. Connect scan will be used for the rest of this scan.");
        }

        return sent != SOCKET_ERROR;
    }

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

    struct Inflight
    {
        int port = 0;
        uint16_t localPort = 0;
        ProbeKey key{};
    };

    bool Cancelled(const std::atomic<bool>* cancelRequested)
    {
        return cancelRequested != nullptr && cancelRequested->load();
    }
}

SynScanOutcome SynScanner::ScanPorts(
    uint32_t ipAddressNbo,
    const std::vector<int>& ports,
    int timeoutMs,
    int timeoutRetries,
    const std::atomic<bool>* cancelRequested)
{
    SynScanOutcome outcome;
    if (!EnsureReady())
    {
        return outcome;
    }

    Engine& engine = GetEngine();
    if (engine.state != EngineState::Ready)
    {
        return outcome;
    }

    const int boundedTimeout = std::max(100, timeoutMs);
    int attemptsRemaining = std::max(0, timeoutRetries) + 1;
    std::vector<int> pending = ports;
    std::vector<NativePortResult> results;
    results.reserve(ports.size());

    while (!pending.empty() && attemptsRemaining-- > 0 && !Cancelled(cancelRequested))
    {
        std::vector<Inflight> inflight;
        inflight.reserve(pending.size());

        for (int port : pending)
        {
            if (Cancelled(cancelRequested) || engine.state != EngineState::Ready)
            {
                outcome.available = false;
                return outcome;
            }

            if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
            {
                outcome.available = false;
                return outcome;
            }

            Inflight item;
            item.port = port;
            item.localPort = engine.nextPort.fetch_add(1);
            if (item.localPort < 40000 || item.localPort > 60000)
            {
                engine.nextPort.store(40000);
                item.localPort = engine.nextPort.fetch_add(1);
            }

            item.key.remoteIpNbo = ipAddressNbo;
            item.key.remotePort = static_cast<uint16_t>(port);
            item.key.localPort = item.localPort;

            {
                std::lock_guard<std::mutex> lock(engine.mutex);
                engine.waits[item.key] = ProbeWait{};
            }

            if (!SendSyn(ipAddressNbo, static_cast<uint16_t>(port), item.localPort))
            {
                std::lock_guard<std::mutex> lock(engine.mutex);
                engine.waits.erase(item.key);
                outcome.available = false;
                return outcome;
            }

            inflight.push_back(item);
        }

        const auto deadline = std::chrono::steady_clock::now() + std::chrono::milliseconds(boundedTimeout);
        {
            std::unique_lock<std::mutex> lock(engine.mutex);
            engine.changed.wait_until(lock, deadline, [&]()
            {
                if (Cancelled(cancelRequested) || engine.state != EngineState::Ready)
                {
                    return true;
                }

                for (const Inflight& item : inflight)
                {
                    auto found = engine.waits.find(item.key);
                    if (found == engine.waits.end() || !found->second.done)
                    {
                        return false;
                    }
                }

                return true;
            });
        }

        std::vector<int> retry;
        for (const Inflight& item : inflight)
        {
            int state = PORT_STATE_TIMED_OUT;
            {
                std::lock_guard<std::mutex> lock(engine.mutex);
                auto found = engine.waits.find(item.key);
                if (found != engine.waits.end() && found->second.done)
                {
                    state = found->second.state;
                }

                engine.waits.erase(item.key);
            }

            bool retryLater = state == PORT_STATE_TIMED_OUT && attemptsRemaining > 0;
            if (state == PORT_STATE_OPEN || state == PORT_STATE_CLOSED)
            {
                ScanThrottle::Instance().RecordConnectResult(false);
            }
            else if (state == PORT_STATE_TIMED_OUT && !retryLater)
            {
                ScanThrottle::Instance().RecordConnectResult(true);
            }

            if (retryLater)
            {
                retry.push_back(item.port);
                continue;
            }

            NativePortResult result{};
            result.port = item.port;
            result.state = state;
            CopyText(result.serviceName, sizeof(result.serviceName), TcpScanner::GetServiceName(item.port));
            results.push_back(result);
        }

        pending.swap(retry);
    }

    for (int port : pending)
    {
        NativePortResult result{};
        result.port = port;
        result.state = Cancelled(cancelRequested) ? PORT_STATE_NOT_CHECKED : PORT_STATE_TIMED_OUT;
        CopyText(result.serviceName, sizeof(result.serviceName), TcpScanner::GetServiceName(port));
        results.push_back(result);
        if (result.state == PORT_STATE_TIMED_OUT)
        {
            ScanThrottle::Instance().RecordConnectResult(true);
        }
    }

    outcome.available = engine.state == EngineState::Ready;
    outcome.results = std::move(results);
    return outcome;
}

void SynScanner::Shutdown()
{
    Engine& engine = GetEngine();
    std::thread receiver;
    SOCKET sendSocket = INVALID_SOCKET;
    SOCKET recvSocket = INVALID_SOCKET;

    {
        std::lock_guard<std::mutex> lock(engine.mutex);
        engine.stop.store(true);
        sendSocket = engine.sendSocket;
        recvSocket = engine.recvSocket;
        engine.sendSocket = INVALID_SOCKET;
        engine.recvSocket = INVALID_SOCKET;
        receiver.swap(engine.receiver);
        engine.waits.clear();
        if (engine.state == EngineState::Ready)
        {
            engine.state = EngineState::Untried;
        }
    }

    if (recvSocket != INVALID_SOCKET)
    {
        closesocket(recvSocket);
    }

    if (receiver.joinable())
    {
        receiver.join();
    }

    if (sendSocket != INVALID_SOCKET)
    {
        closesocket(sendSocket);
    }
}
