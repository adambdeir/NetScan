#include "IpRangeHelper.h"

#include <WinSock2.h>
#include <WS2tcpip.h>
#include <sstream>

namespace
{
    // Parses a dotted IPv4 string into host byte order. Returns false on a malformed address.
    bool TryParseIpv4HostOrder(const std::string& ipText, uint32_t& hostOrder)
    {
        IN_ADDR parsedAddress{};
        if (InetPtonA(AF_INET, ipText.c_str(), &parsedAddress) != 1)
        {
            return false;
        }

        hostOrder = ntohl(parsedAddress.S_un.S_addr);
        return true;
    }

    // Trims surrounding whitespace so "172.16.1.0 - 172.16.11.255" style input still parses.
    std::string Trim(const std::string& value)
    {
        size_t start = value.find_first_not_of(" \t\r\n");
        size_t end = value.find_last_not_of(" \t\r\n");
        return start == std::string::npos ? std::string() : value.substr(start, end - start + 1);
    }
}

ParsedIpRange IpRangeHelper::ParseCidrRange(const std::string& subnetCidr)
{
    return ParseTargets(subnetCidr);
}

ParsedIpRange IpRangeHelper::ParseTargets(const std::string& targetSpec)
{
    ParsedIpRange result;

    try
    {
        std::string spec = Trim(targetSpec);

        // ---- Inclusive start-end range form: "172.16.1.0-172.16.11.255" --------------------------
        size_t dashIndex = spec.find('-');
        if (dashIndex != std::string::npos)
        {
            std::string startText = Trim(spec.substr(0, dashIndex));
            std::string endText = Trim(spec.substr(dashIndex + 1));

            uint32_t startHostOrder = 0;
            uint32_t endHostOrder = 0;
            if (!TryParseIpv4HostOrder(startText, startHostOrder) ||
                !TryParseIpv4HostOrder(endText, endHostOrder))
            {
                result.errorMessage = "IP range must be formatted as startIP-endIP, for example 172.16.1.0-172.16.11.255.";
                return result;
            }

            if (startHostOrder > endHostOrder)
            {
                result.errorMessage = "IP range start address must be less than or equal to the end address.";
                return result;
            }

            uint64_t count = static_cast<uint64_t>(endHostOrder) - startHostOrder + 1;
            if (count > IpRangeHelper::MaxHostAddresses)
            {
                result.errorMessage = "IP range is too large. The scanner allows up to " +
                    std::to_string(IpRangeHelper::MaxHostAddresses) + " addresses per scan.";
                return result;
            }

            // An explicit range is scanned inclusively, including .0 and .255 of each block, because
            // the operator named exact boundaries rather than a network/broadcast pair.
            result.hostAddressesNbo.reserve(static_cast<size_t>(count));
            for (uint64_t current = startHostOrder; current <= endHostOrder; ++current)
            {
                result.hostAddressesNbo.push_back(HostOrderToNetworkOrder(static_cast<uint32_t>(current)));
            }

            result.isValid = !result.hostAddressesNbo.empty();
            if (!result.isValid)
            {
                result.errorMessage = "IP range did not contain any addresses.";
            }

            return result;
        }

        // ---- CIDR form: "192.168.0.0/24" -----------------------------------------------------------
        size_t slashIndex = spec.find('/');
        if (slashIndex == std::string::npos)
        {
            result.errorMessage = "Target must be a CIDR (IPv4/prefix) or an IP range (startIP-endIP).";
            return result;
        }

        std::string ipText = Trim(spec.substr(0, slashIndex));
        int cidr = std::stoi(spec.substr(slashIndex + 1));

        // /12 through /32. Larger prefixes are rejected by MaxHostAddresses (a /12 is about 1M hosts).
        if (cidr < 12 || cidr > 32)
        {
            result.errorMessage = "CIDR prefix must be between /16 and /32.";
            return result;
        }

        uint32_t ipHostOrder = 0;
        if (!TryParseIpv4HostOrder(ipText, ipHostOrder))
        {
            result.errorMessage = "Subnet IPv4 address could not be parsed.";
            return result;
        }

        // /31 and /32 have no separate network/broadcast addresses, so every address is scanned.
        if (cidr >= 31)
        {
            uint32_t maskHostOrder = (cidr == 32) ? 0xFFFFFFFFu : 0xFFFFFFFEu;
            uint32_t networkHostOrder = ipHostOrder & maskHostOrder;
            uint32_t lastHostOrder = networkHostOrder | ~maskHostOrder;

            for (uint64_t current = networkHostOrder; current <= lastHostOrder; ++current)
            {
                result.hostAddressesNbo.push_back(HostOrderToNetworkOrder(static_cast<uint32_t>(current)));
            }
        }
        else
        {
            uint32_t maskHostOrder = 0xFFFFFFFFu << (32 - cidr);
            uint32_t networkHostOrder = ipHostOrder & maskHostOrder;
            uint32_t broadcastHostOrder = networkHostOrder | ~maskHostOrder;

            uint64_t usableCount = static_cast<uint64_t>(broadcastHostOrder) - networkHostOrder - 1;
            if (usableCount > IpRangeHelper::MaxHostAddresses)
            {
                result.errorMessage = "CIDR range is too large. The scanner allows up to " +
                    std::to_string(MaxHostAddresses) + " addresses per scan.";
                return result;
            }

            for (uint32_t current = networkHostOrder + 1; current < broadcastHostOrder; ++current)
            {
                result.hostAddressesNbo.push_back(HostOrderToNetworkOrder(current));
            }
        }

        result.isValid = !result.hostAddressesNbo.empty();
        if (!result.isValid)
        {
            result.errorMessage = "CIDR range did not contain usable host addresses.";
        }
    }
    catch (const std::exception& ex)
    {
        result.errorMessage = std::string("Target parsing failed: ") + ex.what();
    }
    catch (...)
    {
        result.errorMessage = "Target parsing failed with an unknown native error.";
    }

    return result;
}

std::string IpRangeHelper::ToString(uint32_t ipAddressNbo)
{
    IN_ADDR address{};
    address.S_un.S_addr = ipAddressNbo;

    char buffer[INET_ADDRSTRLEN]{};
    if (InetNtopA(AF_INET, &address, buffer, static_cast<DWORD>(sizeof(buffer))) == nullptr)
    {
        return "0.0.0.0";
    }

    return std::string(buffer);
}

uint32_t IpRangeHelper::HostOrderToNetworkOrder(uint32_t ipAddressHostOrder)
{
    return htonl(ipAddressHostOrder);
}

bool IpRangeHelper::TryParseHostInterval(
    const std::string& token,
    bool skipNetworkAndBroadcast,
    HostInterval& interval,
    std::string& errorMessage)
{
    try
    {
        std::string spec = Trim(token);
        if (spec.empty())
        {
            errorMessage = "Target token was empty.";
            return false;
        }

        size_t dashIndex = spec.find('-');
        if (dashIndex != std::string::npos)
        {
            uint32_t startHostOrder = 0;
            uint32_t endHostOrder = 0;
            if (!TryParseIpv4HostOrder(Trim(spec.substr(0, dashIndex)), startHostOrder) ||
                !TryParseIpv4HostOrder(Trim(spec.substr(dashIndex + 1)), endHostOrder))
            {
                errorMessage = "IP range must be formatted as startIP-endIP.";
                return false;
            }

            if (startHostOrder > endHostOrder)
            {
                errorMessage = "IP range start address must be less than or equal to the end address.";
                return false;
            }

            interval.firstHostOrder = startHostOrder;
            interval.lastHostOrder = endHostOrder;
            return true;
        }

        size_t slashIndex = spec.find('/');
        std::string ipText = slashIndex == std::string::npos ? spec : Trim(spec.substr(0, slashIndex));
        int cidr = 32;
        if (slashIndex != std::string::npos)
        {
            cidr = std::stoi(Trim(spec.substr(slashIndex + 1)));
        }

        if (cidr < 0 || cidr > 32)
        {
            errorMessage = "CIDR prefix must be between /0 and /32.";
            return false;
        }

        uint32_t ipHostOrder = 0;
        if (!TryParseIpv4HostOrder(ipText, ipHostOrder))
        {
            errorMessage = "IPv4 address could not be parsed: " + ipText;
            return false;
        }

        uint32_t maskHostOrder = cidr == 0 ? 0u : (0xFFFFFFFFu << (32 - cidr));
        uint32_t networkHostOrder = ipHostOrder & maskHostOrder;
        uint32_t broadcastHostOrder = networkHostOrder | ~maskHostOrder;

        if (skipNetworkAndBroadcast && cidr < 31)
        {
            if (broadcastHostOrder <= networkHostOrder + 1)
            {
                errorMessage = "CIDR did not contain a usable host address.";
                return false;
            }

            interval.firstHostOrder = networkHostOrder + 1;
            interval.lastHostOrder = broadcastHostOrder - 1;
            return true;
        }

        interval.firstHostOrder = networkHostOrder;
        interval.lastHostOrder = broadcastHostOrder;
        return true;
    }
    catch (const std::exception& ex)
    {
        errorMessage = std::string("Target token could not be parsed: ") + ex.what();
        return false;
    }
}
