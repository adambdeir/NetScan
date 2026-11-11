#include "SnmpHelper.h"

#include "ScanThrottle.h"

#include <WinSock2.h>
#include <algorithm>
#include <cstring>
#include <sstream>
#include <vector>

namespace
{
    // Fully BER-encoded object identifiers (tag 0x06 + length + bytes) for the SNMP system group.
    const std::vector<unsigned char> OidSysDescr   = { 0x06, 0x08, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x01, 0x01, 0x00 };
    const std::vector<unsigned char> OidSysObjectId= { 0x06, 0x08, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x01, 0x02, 0x00 };
    const std::vector<unsigned char> OidSysContact = { 0x06, 0x08, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x01, 0x04, 0x00 };
    const std::vector<unsigned char> OidSysName    = { 0x06, 0x08, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x01, 0x05, 0x00 };
    const std::vector<unsigned char> OidSysLocation= { 0x06, 0x08, 0x2B, 0x06, 0x01, 0x02, 0x01, 0x01, 0x06, 0x00 };

    void AppendLength(std::vector<unsigned char>& packet, size_t length)
    {
        if (length < 128)
        {
            packet.push_back(static_cast<unsigned char>(length));
            return;
        }

        packet.push_back(0x81);
        packet.push_back(static_cast<unsigned char>(length));
    }

    // Builds an SNMPv2c GET request for a single, fully-encoded OID TLV.
    std::vector<unsigned char> BuildGetRequest(const std::string& community, const std::vector<unsigned char>& oidTlv)
    {
        std::vector<unsigned char> variableBinding;
        variableBinding.insert(variableBinding.end(), oidTlv.begin(), oidTlv.end());
        variableBinding.push_back(0x05); // NULL value placeholder
        variableBinding.push_back(0x00);

        std::vector<unsigned char> variableBindingSeq;
        variableBindingSeq.push_back(0x30);
        AppendLength(variableBindingSeq, variableBinding.size());
        variableBindingSeq.insert(variableBindingSeq.end(), variableBinding.begin(), variableBinding.end());

        std::vector<unsigned char> variableBindingList;
        variableBindingList.push_back(0x30);
        AppendLength(variableBindingList, variableBindingSeq.size());
        variableBindingList.insert(variableBindingList.end(), variableBindingSeq.begin(), variableBindingSeq.end());

        std::vector<unsigned char> pdu = {
            0x02, 0x04, 0x01, 0x02, 0x03, 0x04, // request id
            0x02, 0x01, 0x00,                   // error status
            0x02, 0x01, 0x00                    // error index
        };
        pdu.insert(pdu.end(), variableBindingList.begin(), variableBindingList.end());

        std::vector<unsigned char> getRequest;
        getRequest.push_back(0xA0); // GET request PDU tag
        AppendLength(getRequest, pdu.size());
        getRequest.insert(getRequest.end(), pdu.begin(), pdu.end());

        std::vector<unsigned char> body = { 0x02, 0x01, 0x01, 0x04 }; // version = v2c (1), community string tag
        AppendLength(body, community.size());
        body.insert(body.end(), community.begin(), community.end());
        body.insert(body.end(), getRequest.begin(), getRequest.end());

        std::vector<unsigned char> packet;
        packet.push_back(0x30);
        AppendLength(packet, body.size());
        packet.insert(packet.end(), body.begin(), body.end());
        return packet;
    }

    bool TryReadBerLength(const unsigned char* data, int totalLength, int& offset, int& valueLength)
    {
        if (offset >= totalLength)
        {
            return false;
        }

        unsigned char firstLengthByte = data[offset++];
        if ((firstLengthByte & 0x80) == 0)
        {
            valueLength = firstLengthByte;
            return offset + valueLength <= totalLength;
        }

        int lengthByteCount = firstLengthByte & 0x7F;
        if (lengthByteCount <= 0 || lengthByteCount > 2 || offset + lengthByteCount > totalLength)
        {
            return false;
        }

        valueLength = 0;
        for (int index = 0; index < lengthByteCount; ++index)
        {
            valueLength = (valueLength << 8) | data[offset++];
        }

        return valueLength >= 0 && offset + valueLength <= totalLength;
    }

    std::string PrintableAscii(const unsigned char* data, int length)
    {
        std::string text;
        for (int index = 0; index < length; ++index)
        {
            unsigned char value = data[index];
            if (value >= 32 && value <= 126)
            {
                text.push_back(static_cast<char>(value));
            }
        }

        if (text.size() > 500)
        {
            text.resize(500);
        }

        return text;
    }

    // Decodes a BER OID value (without the leading tag/length) into dotted decimal text.
    std::string FormatOid(const unsigned char* data, int length)
    {
        if (length <= 0)
        {
            return "";
        }

        std::ostringstream oid;
        int firstByte = data[0];
        oid << (firstByte / 40) << "." << (firstByte % 40);

        unsigned long value = 0;
        for (int index = 1; index < length; ++index)
        {
            value = (value << 7) | (data[index] & 0x7F);
            if ((data[index] & 0x80) == 0)
            {
                oid << "." << value;
                value = 0;
            }
        }

        return oid.str();
    }

    // Finds the requested OID inside the response and returns the value that immediately follows it.
    bool TryExtractValueForOid(
        const unsigned char* data,
        int length,
        const std::vector<unsigned char>& oidTlv,
        std::string& value)
    {
        int oidLength = static_cast<int>(oidTlv.size());
        for (int index = 0; index <= length - oidLength; ++index)
        {
            if (std::memcmp(data + index, oidTlv.data(), oidLength) != 0)
            {
                continue;
            }

            int offset = index + oidLength;
            if (offset >= length)
            {
                return false;
            }

            unsigned char tag = data[offset++];
            int valueLength = 0;
            if (!TryReadBerLength(data, length, offset, valueLength))
            {
                return false;
            }

            if (tag == 0x04) // OCTET STRING
            {
                value = PrintableAscii(data + offset, valueLength);
                return !value.empty();
            }

            if (tag == 0x06) // OBJECT IDENTIFIER
            {
                value = FormatOid(data + offset, valueLength);
                return !value.empty();
            }

            // Other ASN.1 types (integers, time ticks, etc.) are not used for identity text.
            return false;
        }

        return false;
    }

    // Sends a single SNMP GET and waits up to timeoutMs for the value of the requested OID.
    bool QueryOid(
        SOCKET socketHandle,
        const sockaddr_in& address,
        const std::string& community,
        const std::vector<unsigned char>& oidTlv,
        int timeoutMs,
        std::string& value)
    {
        if (!ScanThrottle::Instance().AcquireProbe(address.sin_addr.s_addr))
        {
            return false;
        }

        std::vector<unsigned char> request = BuildGetRequest(community, oidTlv);
        sendto(
            socketHandle,
            reinterpret_cast<const char*>(request.data()),
            static_cast<int>(request.size()),
            0,
            reinterpret_cast<const sockaddr*>(&address),
            sizeof(address));

        fd_set readSet;
        FD_ZERO(&readSet);
        FD_SET(socketHandle, &readSet);

        timeval timeout{};
        timeout.tv_sec = timeoutMs / 1000;
        timeout.tv_usec = (timeoutMs % 1000) * 1000;

        if (select(0, &readSet, nullptr, nullptr, &timeout) <= 0)
        {
            return false;
        }

        unsigned char response[2048]{};
        int received = recv(socketHandle, reinterpret_cast<char*>(response), sizeof(response), 0);
        if (received <= 0)
        {
            return false;
        }

        return TryExtractValueForOid(response, received, oidTlv, value);
    }
}

SnmpProbeResult SnmpHelper::ProbeSystemInfo(uint32_t ipAddressNbo, const std::string& community, int timeoutMs)
{
    SnmpProbeResult result;
    SOCKET socketHandle = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (socketHandle == INVALID_SOCKET)
    {
        return result;
    }

    try
    {
        std::string effectiveCommunity = community.empty() ? "public" : community;

        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo;
        address.sin_port = htons(161);

        // Probe sysDescr first. If the device does not answer, it almost certainly is not SNMP
        // reachable with this community, so we avoid wasting four more timeouts.
        std::string sysDescr;
        if (QueryOid(socketHandle, address, effectiveCommunity, OidSysDescr, timeoutMs, sysDescr))
        {
            result.responded = true;
            result.sysDescr = sysDescr;

            QueryOid(socketHandle, address, effectiveCommunity, OidSysName, timeoutMs, result.sysName);
            QueryOid(socketHandle, address, effectiveCommunity, OidSysObjectId, timeoutMs, result.sysObjectId);
            QueryOid(socketHandle, address, effectiveCommunity, OidSysLocation, timeoutMs, result.sysLocation);
            QueryOid(socketHandle, address, effectiveCommunity, OidSysContact, timeoutMs, result.sysContact);
        }
    }
    catch (...)
    {
        // SNMP is optional discovery. Failures are ignored so unreachable UDP does not fail the scan.
    }

    closesocket(socketHandle);
    return result;
}

SnmpProbeResult SnmpHelper::ProbeSysDescr(uint32_t ipAddressNbo, const std::string& community, int timeoutMs)
{
    return ProbeSystemInfo(ipAddressNbo, community, timeoutMs);
}

std::string SnmpHelper::ExtractPrintableText(const unsigned char* data, int length)
{
    std::string best;
    std::string current;

    for (int index = 0; index < length; ++index)
    {
        unsigned char value = data[index];
        if (value >= 32 && value <= 126)
        {
            current.push_back(static_cast<char>(value));
            continue;
        }

        if (current.size() > best.size())
        {
            best = current;
        }

        current.clear();
    }

    if (current.size() > best.size())
    {
        best = current;
    }

    if (best.size() > 500)
    {
        best.resize(500);
    }

    return best;
}
