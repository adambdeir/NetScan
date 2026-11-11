#include "IcmpHelper.h"

#include "ScanThrottle.h"

#include <WinSock2.h>
#include <Windows.h>
#include <Iphlpapi.h>
#include <IcmpAPI.h>
#include <vector>

IcmpProbeResult IcmpHelper::Probe(uint32_t ipAddressNbo, int timeoutMs)
{
    IcmpProbeResult result;
    if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
    {
        result.errorMessage = "ICMP probe cancelled.";
        return result;
    }

    HANDLE icmpHandle = IcmpCreateFile();
    if (icmpHandle == INVALID_HANDLE_VALUE)
    {
        result.errorMessage = "IcmpCreateFile failed.";
        return result;
    }

    try
    {
        constexpr char requestData[] = "NetScan";
        DWORD replySize = sizeof(ICMP_ECHO_REPLY) + sizeof(requestData) + 16;
        std::vector<unsigned char> replyBuffer(replySize);

        // ICMP echo can be blocked by Windows Firewall or network policy. A timeout is
        // reported as no response, not as a fatal scanner error.
        DWORD replies = IcmpSendEcho(
            icmpHandle,
            ipAddressNbo,
            const_cast<char*>(requestData),
            static_cast<WORD>(sizeof(requestData)),
            nullptr,
            replyBuffer.data(),
            replySize,
            static_cast<DWORD>(timeoutMs));

        if (replies > 0)
        {
            auto* reply = reinterpret_cast<PICMP_ECHO_REPLY>(replyBuffer.data());
            result.succeeded = reply->Status == IP_SUCCESS;
            result.roundTripTimeMs = reply->RoundTripTime;
            result.ttl = reply->Options.Ttl;
        }
        else
        {
            result.errorMessage = "ICMP echo did not receive a response.";
        }
    }
    catch (...)
    {
        result.errorMessage = "ICMP probe failed with an unknown native error.";
    }

    IcmpCloseHandle(icmpHandle);
    return result;
}
