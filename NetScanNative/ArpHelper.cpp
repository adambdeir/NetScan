#include "ArpHelper.h"

#include "ScanThrottle.h"

#include <WinSock2.h>
#include <Windows.h>
#include <Iphlpapi.h>

#include <atomic>
#include <chrono>
#include <iomanip>
#include <memory>
#include <sstream>
#include <thread>
#include <vector>

namespace
{
    // Live neighbors answer ARP in a few milliseconds. SendARP itself waits through the stack's
    // retry timer (often about three seconds) when nobody answers, which dominates an empty subnet.
    ArpResult SendArpBlocking(uint32_t ipAddressNbo)
    {
        ArpResult result;

        try
        {
            // SendARP is useful only on the local Layer 2 segment. A miss does not prove the host is down.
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

                result.macText = ArpHelper::FormatMacAddress(result.macAddress, result.macLength);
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

    bool TryReadNeighborCache(uint32_t ipAddressNbo, ArpResult& result)
    {
        ULONG tableSize = 0;
        if (GetIpNetTable(nullptr, &tableSize, FALSE) != ERROR_INSUFFICIENT_BUFFER || tableSize == 0)
        {
            return false;
        }

        std::vector<unsigned char> buffer(tableSize);
        auto* table = reinterpret_cast<MIB_IPNETTABLE*>(buffer.data());
        if (GetIpNetTable(table, &tableSize, FALSE) != NO_ERROR)
        {
            return false;
        }

        for (DWORD index = 0; index < table->dwNumEntries; ++index)
        {
            const MIB_IPNETROW& row = table->table[index];
            if (row.dwAddr != ipAddressNbo)
            {
                continue;
            }

            // Invalid and incomplete rows are not a usable MAC. Dynamic and static entries are.
            if (row.dwType == MIB_IPNET_TYPE_INVALID || row.dwPhysAddrLen == 0 || row.dwPhysAddrLen > 6)
            {
                return false;
            }

            result.succeeded = true;
            result.macLength = static_cast<int>(row.dwPhysAddrLen);
            for (int macIndex = 0; macIndex < result.macLength; ++macIndex)
            {
                result.macAddress[macIndex] = row.bPhysAddr[macIndex];
            }

            result.macText = ArpHelper::FormatMacAddress(result.macAddress, result.macLength);
            return true;
        }

        return false;
    }
}

ArpResult ArpHelper::Probe(uint32_t ipAddressNbo)
{
    ArpResult result;
    if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
    {
        result.errorMessage = "ARP probe cancelled.";
        return result;
    }

    try
    {
        if (TryReadNeighborCache(ipAddressNbo, result))
        {
            return result;
        }

        // Cap detached SendARP calls so a large range cannot create one stuck thread per address.
        static std::atomic<int> backgroundArp{ 0 };
        constexpr int maxBackgroundArp = 256;
        constexpr int arpWaitMs = 400;
        if (backgroundArp.load() >= maxBackgroundArp)
        {
            result.errorMessage = "ARP concurrency cap reached before a MAC reply.";
            return result;
        }

        auto shared = std::make_shared<ArpResult>();
        auto finished = std::make_shared<std::atomic<bool>>(false);
        backgroundArp.fetch_add(1);
        std::thread([ipAddressNbo, shared, finished]()
        {
            *shared = SendArpBlocking(ipAddressNbo);
            finished->store(true);
            backgroundArp.fetch_sub(1);
        }).detach();

        const auto deadline = std::chrono::steady_clock::now() + std::chrono::milliseconds(arpWaitMs);
        while (!finished->load() && std::chrono::steady_clock::now() < deadline)
        {
            std::this_thread::sleep_for(std::chrono::milliseconds(15));
        }

        if (finished->load())
        {
            return *shared;
        }

        if (TryReadNeighborCache(ipAddressNbo, result))
        {
            return result;
        }

        result.errorMessage = "ARP did not return a MAC address within the wait cap.";
        return result;
    }
    catch (...)
    {
        result.errorMessage = "ARP probe failed with an unknown native error.";
        return result;
    }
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
