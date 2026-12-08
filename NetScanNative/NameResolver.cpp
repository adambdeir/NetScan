#include "NameResolver.h"

#include "IpRangeHelper.h"
#include "UdpDiscoveryHelper.h"

#include <WinSock2.h>
#include <WS2tcpip.h>
#include <Windows.h>
#include <algorithm>
#include <cctype>
#include <cstring>
#include <fstream>
#include <mutex>
#include <sstream>
#include <vector>

namespace
{
    // Copies value into a fixed native buffer and guarantees null termination.
    void SetText(char* destination, int destinationSize, const std::string& value)
    {
        if (destination == nullptr || destinationSize <= 0)
        {
            return;
        }

        int copyLength = static_cast<int>(std::min<size_t>(value.size(), static_cast<size_t>(destinationSize - 1)));
        std::memset(destination, 0, destinationSize);
        if (copyLength > 0)
        {
            std::memcpy(destination, value.c_str(), copyLength);
        }
    }

    // Appends a discovery note fragment to a fixed buffer without overflowing it.
    void AppendNote(char* notes, int notesLength, const std::string& fragment)
    {
        if (notes == nullptr || notesLength <= 0 || fragment.empty())
        {
            return;
        }

        int currentLength = 0;
        while (currentLength < notesLength && notes[currentLength] != '\0')
        {
            ++currentLength;
        }

        std::string current(notes, static_cast<size_t>(currentLength));
        std::string combined = current.empty() ? fragment : current + " | " + fragment;
        SetText(notes, notesLength, combined);
    }

    bool IsUsableName(const std::string& name)
    {
        if (name.empty())
        {
            return false;
        }

        // Reject numeric-only strings that are just the IP echoed back.
        return std::any_of(name.begin(), name.end(), [](unsigned char value)
        {
            return std::isalpha(value) != 0;
        });
    }

    std::string StripTrailingDot(const std::string& name)
    {
        std::string cleaned = name;
        while (!cleaned.empty() && (cleaned.back() == '.' || cleaned.back() == ' '))
        {
            cleaned.pop_back();
        }

        size_t start = 0;
        while (start < cleaned.size() && (cleaned[start] == ' ' || cleaned[start] == '.'))
        {
            ++start;
        }

        return start == 0 ? cleaned : cleaned.substr(start);
    }

    bool LooksLikeIpv4(const std::string& value)
    {
        in_addr address{};
        return inet_pton(AF_INET, value.c_str(), &address) == 1;
    }

    bool LooksLikeHostNameToken(const std::string& name)
    {
        std::string cleaned = StripTrailingDot(name);
        if (cleaned.empty() || cleaned.size() > 253)
        {
            return false;
        }

        if (LooksLikeIpv4(cleaned))
        {
            return false;
        }

        std::string lowered;
        lowered.resize(cleaned.size());
        std::transform(cleaned.begin(), cleaned.end(), lowered.begin(),
            [](unsigned char value) { return static_cast<char>(std::tolower(value)); });
        if (lowered == "localhost" || lowered == "local" || lowered == "unknown")
        {
            return false;
        }

        bool hasLetter = false;
        for (unsigned char ch : cleaned)
        {
            if (std::isalpha(ch) != 0)
            {
                hasLetter = true;
                continue;
            }

            if (std::isdigit(ch) != 0 || ch == '-' || ch == '.')
            {
                continue;
            }

            return false;
        }

        return hasLetter;
    }

    // One hosts-file row: address in network byte order plus every name on that line.
    struct HostsFileRow
    {
        uint32_t ipAddressNbo = 0;
        std::vector<std::string> names;
    };

    const std::vector<HostsFileRow>& LoadHostsFile()
    {
        static std::mutex mutex;
        static bool loaded = false;
        static std::vector<HostsFileRow> rows;

        std::lock_guard<std::mutex> lock(mutex);
        if (loaded)
        {
            return rows;
        }

        loaded = true;
        char windowsDirectory[MAX_PATH]{};
        if (GetWindowsDirectoryA(windowsDirectory, MAX_PATH) == 0)
        {
            return rows;
        }

        std::string hostsPath = std::string(windowsDirectory) + "\\System32\\drivers\\etc\\hosts";
        std::ifstream reader(hostsPath);
        if (!reader)
        {
            return rows;
        }

        std::string line;
        while (std::getline(reader, line))
        {
            size_t comment = line.find('#');
            if (comment != std::string::npos)
            {
                line = line.substr(0, comment);
            }

            std::stringstream tokens(line);
            std::string ipText;
            if (!(tokens >> ipText))
            {
                continue;
            }

            in_addr address{};
            if (inet_pton(AF_INET, ipText.c_str(), &address) != 1)
            {
                continue;
            }

            HostsFileRow row;
            row.ipAddressNbo = address.s_addr;
            std::string name;
            while (tokens >> name)
            {
                name = StripTrailingDot(name);
                if (LooksLikeHostNameToken(name))
                {
                    row.names.push_back(name);
                }
            }

            if (!row.names.empty())
            {
                rows.push_back(std::move(row));
            }
        }

        return rows;
    }

    std::string TrimControlChars(const std::string& value)
    {
        std::string trimmed;
        for (char raw : value)
        {
            unsigned char ch = static_cast<unsigned char>(raw);
            if (ch >= 32 && ch <= 126)
            {
                trimmed.push_back(raw);
            }
        }

        // Strip trailing spaces left by fixed-width NetBIOS names.
        while (!trimmed.empty() && trimmed.back() == ' ')
        {
            trimmed.pop_back();
        }

        return trimmed;
    }

    // Encodes a 16-byte NetBIOS name using the standard first-level half-ASCII encoding.
    std::string EncodeNetBiosName(const unsigned char rawName[16])
    {
        std::string encoded;
        for (int index = 0; index < 16; ++index)
        {
            unsigned char value = rawName[index];
            encoded.push_back(static_cast<char>('A' + ((value >> 4) & 0x0F)));
            encoded.push_back(static_cast<char>('A' + (value & 0x0F)));
        }

        return encoded;
    }

    // Reads a (possibly compressed) DNS name starting at offset. Returns the dotted name and advances
    // offset past the name in the question/answer stream (following the first pointer if present).
    std::string ReadDnsName(const unsigned char* data, int length, int& offset)
    {
        std::string name;
        int currentOffset = offset;
        bool jumped = false;
        int safetyCounter = 0;

        while (currentOffset < length && safetyCounter++ < 128)
        {
            unsigned char labelLength = data[currentOffset];

            if ((labelLength & 0xC0) == 0xC0)
            {
                if (currentOffset + 1 >= length)
                {
                    break;
                }

                int pointer = ((labelLength & 0x3F) << 8) | data[currentOffset + 1];
                if (!jumped)
                {
                    offset = currentOffset + 2;
                    jumped = true;
                }

                currentOffset = pointer;
                continue;
            }

            if (labelLength == 0)
            {
                if (!jumped)
                {
                    offset = currentOffset + 1;
                }

                break;
            }

            currentOffset++;
            if (currentOffset + labelLength > length)
            {
                break;
            }

            if (!name.empty())
            {
                name.push_back('.');
            }

            name.append(reinterpret_cast<const char*>(data + currentOffset), labelLength);
            currentOffset += labelLength;
        }

        return name;
    }

    // Builds a DNS-format question (label sequence) from a dotted name.
    void AppendDnsQuestionName(std::vector<unsigned char>& packet, const std::string& dottedName)
    {
        std::stringstream stream(dottedName);
        std::string label;
        while (std::getline(stream, label, '.'))
        {
            if (label.empty())
            {
                continue;
            }

            packet.push_back(static_cast<unsigned char>(label.size()));
            packet.insert(packet.end(), label.begin(), label.end());
        }

        packet.push_back(0x00);
    }
}

bool NameResolver::TryReverseDnsName(
    uint32_t ipAddressNbo,
    char* outputName,
    int outputNameLength,
    char* notes,
    int notesLength)
{
    try
    {
        sockaddr_in address{};
        address.sin_family = AF_INET;
        // ipAddressNbo is already network byte order. Assign directly; do NOT reverse again.
        address.sin_addr.s_addr = ipAddressNbo;

        char hostName[NI_MAXHOST]{};
        int result = getnameinfo(
            reinterpret_cast<sockaddr*>(&address),
            sizeof(address),
            hostName,
            static_cast<DWORD>(sizeof(hostName)),
            nullptr,
            0,
            NI_NAMEREQD);

        if (result != 0)
        {
            AppendNote(notes, notesLength, "Reverse DNS no PTR record or timeout.");
            return false;
        }

        std::string resolved = TrimControlChars(hostName);
        if (!IsUsableName(resolved))
        {
            AppendNote(notes, notesLength, "Reverse DNS no PTR record or timeout.");
            return false;
        }

        SetText(outputName, outputNameLength, resolved);
        return true;
    }
    catch (...)
    {
        AppendNote(notes, notesLength, "Reverse DNS lookup raised a native error.");
        return false;
    }
}

bool NameResolver::TryNetBiosNodeStatus(
    uint32_t ipAddressNbo,
    char* outputName,
    int outputNameLength,
    char* notes,
    int notesLength)
{
    // Build a NetBIOS Node Status request for the wildcard name "*".
    unsigned char wildcard[16]{};
    wildcard[0] = '*';
    std::string encodedName = EncodeNetBiosName(wildcard);

    std::vector<unsigned char> packet = {
        0x00, 0x00,             // transaction id
        0x00, 0x00,             // flags
        0x00, 0x01,             // qdcount
        0x00, 0x00,             // ancount
        0x00, 0x00,             // nscount
        0x00, 0x00              // arcount
    };

    packet.push_back(0x20); // encoded name length (32)
    packet.insert(packet.end(), encodedName.begin(), encodedName.end());
    packet.push_back(0x00); // name terminator
    packet.push_back(0x00);
    packet.push_back(0x21); // QTYPE = NBSTAT (0x21)
    packet.push_back(0x00);
    packet.push_back(0x01); // QCLASS = IN

    UdpProbeResponse response = UdpDiscoveryHelper::SendReceive(ipAddressNbo, 137, packet, 1000);
    if (!response.responded || response.bytes.size() < 57)
    {
        AppendNote(notes, notesLength, "NetBIOS Node Status no response (UDP 137 may be blocked or disabled).");
        return false;
    }

    const unsigned char* data = response.bytes.data();
    int length = static_cast<int>(response.bytes.size());

    // Skip the 12-byte header and the echoed question (encoded name + type + class).
    int offset = 12;
    while (offset < length && data[offset] != 0x00)
    {
        offset += data[offset] + 1;
    }
    offset += 1;        // name terminator
    offset += 4;        // QTYPE + QCLASS in the answer name area

    // Answer resource record: skip NAME pointer/labels, TYPE, CLASS, TTL, RDLENGTH.
    // The answer name is usually a 0xC0 compression pointer (2 bytes).
    if (offset + 1 < length && (data[offset] & 0xC0) == 0xC0)
    {
        offset += 2;
    }
    else
    {
        while (offset < length && data[offset] != 0x00)
        {
            offset += data[offset] + 1;
        }
        offset += 1;
    }

    offset += 2; // TYPE
    offset += 2; // CLASS
    offset += 4; // TTL
    offset += 2; // RDLENGTH

    if (offset >= length)
    {
        AppendNote(notes, notesLength, "NetBIOS response was truncated.");
        return false;
    }

    int nameCount = data[offset++];
    std::string workstationName;
    std::string firstUniqueName;

    for (int index = 0; index < nameCount && offset + 18 <= length; ++index)
    {
        std::string rawName(reinterpret_cast<const char*>(data + offset), 15);
        unsigned char suffix = data[offset + 15];
        unsigned char flagsHigh = data[offset + 16];
        bool isGroup = (flagsHigh & 0x80) != 0;
        offset += 18;

        std::string cleaned = TrimControlChars(rawName);
        if (cleaned.empty() || isGroup)
        {
            continue;
        }

        // Suffix 0x00 on a unique name is the workstation/computer name (preferred).
        if (suffix == 0x00 && workstationName.empty())
        {
            workstationName = cleaned;
        }

        if (firstUniqueName.empty())
        {
            firstUniqueName = cleaned;
        }
    }

    std::string best = !workstationName.empty() ? workstationName : firstUniqueName;
    if (best.empty())
    {
        AppendNote(notes, notesLength, "NetBIOS responded but no usable workstation name was found.");
        return false;
    }

    SetText(outputName, outputNameLength, best);
    return true;
}

bool NameResolver::TryLlmnRDiscovery(
    uint32_t /*ipAddressNbo*/,
    char* /*outputName*/,
    int /*outputNameLength*/,
    char* notes,
    int notesLength)
{
    // LLMNR (UDP 5355) resolves NAME -> IP, not IP -> NAME. There is no standardized reverse LLMNR
    // query, and we deliberately avoid spoofing/poisoning techniques. This stub keeps the build clean
    // and the wiring complete.
    // TODO: If a future phase adds candidate names (e.g. from DHCP leases), issue a forward LLMNR
    //       query to confirm ownership of the IP.
    AppendNote(notes, notesLength, "LLMNR reverse lookup not applicable (forward-only protocol).");
    return false;
}

bool NameResolver::TryMdnsDiscovery(
    uint32_t ipAddressNbo,
    char* outputName,
    int outputNameLength,
    char* notes,
    int notesLength)
{
    // Reverse mDNS: ask the host for the PTR record of its in-addr.arpa name. Many Apple, Linux
    // Avahi, printer, NAS, camera, and IoT devices answer with their ".local" host name.
    in_addr address{};
    address.s_addr = ipAddressNbo;
    unsigned char* octets = reinterpret_cast<unsigned char*>(&address.s_addr);

    std::ostringstream reverseName;
    reverseName << static_cast<int>(octets[3]) << "."
                << static_cast<int>(octets[2]) << "."
                << static_cast<int>(octets[1]) << "."
                << static_cast<int>(octets[0]) << ".in-addr.arpa";

    std::vector<unsigned char> packet = {
        0x00, 0x00,             // transaction id (0 for mDNS)
        0x00, 0x00,             // flags
        0x00, 0x01,             // qdcount
        0x00, 0x00,             // ancount
        0x00, 0x00,             // nscount
        0x00, 0x00              // arcount
    };

    AppendDnsQuestionName(packet, reverseName.str());
    packet.push_back(0x00);
    packet.push_back(0x0C);     // QTYPE = PTR
    packet.push_back(0x80);     // QU bit set -> request unicast response
    packet.push_back(0x01);     // QCLASS = IN

    UdpProbeResponse response = UdpDiscoveryHelper::SendReceive(ipAddressNbo, 5353, packet, 1000);
    if (!response.responded || response.bytes.size() < 12)
    {
        AppendNote(notes, notesLength, "mDNS no response (UDP 5353).");
        return false;
    }

    const unsigned char* data = response.bytes.data();
    int length = static_cast<int>(response.bytes.size());

    int answerCount = (data[6] << 8) | data[7];
    if (answerCount <= 0)
    {
        AppendNote(notes, notesLength, "mDNS responded with no answers.");
        return false;
    }

    // Skip header and question section.
    int offset = 12;
    ReadDnsName(data, length, offset);
    offset += 4; // QTYPE + QCLASS

    for (int index = 0; index < answerCount && offset < length; ++index)
    {
        ReadDnsName(data, length, offset); // answer name
        if (offset + 10 > length)
        {
            break;
        }

        int type = (data[offset] << 8) | data[offset + 1];
        offset += 2; // TYPE
        offset += 2; // CLASS
        offset += 4; // TTL
        int rdLength = (data[offset] << 8) | data[offset + 1];
        offset += 2; // RDLENGTH

        if (type == 0x0C) // PTR
        {
            int rdataOffset = offset;
            std::string ptrName = ReadDnsName(data, length, rdataOffset);
            ptrName = TrimControlChars(ptrName);
            if (IsUsableName(ptrName))
            {
                SetText(outputName, outputNameLength, ptrName);
                return true;
            }
        }

        offset += rdLength;
    }

    AppendNote(notes, notesLength, "mDNS responded but no PTR host name was found.");
    return false;
}

bool NameResolver::TryHostsFileName(
    uint32_t ipAddressNbo,
    char* outputName,
    int outputNameLength,
    char* notes,
    int notesLength)
{
    try
    {
        const std::vector<HostsFileRow>& rows = LoadHostsFile();
        std::string bestShort;
        std::string bestFqdn;
        for (const HostsFileRow& row : rows)
        {
            if (row.ipAddressNbo != ipAddressNbo)
            {
                continue;
            }

            for (const std::string& name : row.names)
            {
                if (name.find('.') != std::string::npos)
                {
                    if (bestFqdn.empty())
                    {
                        bestFqdn = name;
                    }
                }
                else if (bestShort.empty())
                {
                    bestShort = name;
                }
            }
        }

        std::string chosen = !bestFqdn.empty() ? bestFqdn : bestShort;
        if (chosen.empty())
        {
            AppendNote(notes, notesLength, "Hosts file has no name for this address.");
            return false;
        }

        SetText(outputName, outputNameLength, chosen);
        return true;
    }
    catch (...)
    {
        AppendNote(notes, notesLength, "Hosts file lookup raised a native error.");
        return false;
    }
}

bool NameResolver::ConfirmForwardDns(
    const std::string& name,
    uint32_t ipAddressNbo,
    std::string& canonicalName)
{
    canonicalName.clear();
    std::string query = StripTrailingDot(name);
    if (!LooksLikeHostNameToken(query))
    {
        return false;
    }

    addrinfo hints{};
    hints.ai_family = AF_INET;
    hints.ai_socktype = SOCK_STREAM;
    hints.ai_flags = AI_CANONNAME;

    addrinfo* resolved = nullptr;
    if (getaddrinfo(query.c_str(), nullptr, &hints, &resolved) != 0 || resolved == nullptr)
    {
        return false;
    }

    bool matched = false;
    std::string canon;
    for (addrinfo* item = resolved; item != nullptr; item = item->ai_next)
    {
        if (item->ai_canonname != nullptr && canon.empty())
        {
            canon = StripTrailingDot(item->ai_canonname);
        }

        if (item->ai_family == AF_INET && item->ai_addr != nullptr)
        {
            const sockaddr_in* address = reinterpret_cast<const sockaddr_in*>(item->ai_addr);
            if (address->sin_addr.s_addr == ipAddressNbo)
            {
                matched = true;
            }
        }
    }

    freeaddrinfo(resolved);

    if (!matched)
    {
        return false;
    }

    if (LooksLikeHostNameToken(canon))
    {
        canonicalName = canon;
    }
    else
    {
        canonicalName = query;
    }

    return true;
}

bool NameResolver::TryLlmnRForwardName(
    uint32_t ipAddressNbo,
    const std::string& candidateName,
    std::string& confirmedName,
    char* notes,
    int notesLength)
{
    confirmedName.clear();
    std::string query = StripTrailingDot(candidateName);
    if (!LooksLikeHostNameToken(query) || query.find('.') != std::string::npos)
    {
        return false;
    }

    std::vector<unsigned char> packet = {
        0x00, 0x01,             // transaction id
        0x00, 0x00,             // flags (standard query)
        0x00, 0x01,             // qdcount
        0x00, 0x00,             // ancount
        0x00, 0x00,             // nscount
        0x00, 0x00              // arcount
    };

    AppendDnsQuestionName(packet, query);
    packet.push_back(0x00);
    packet.push_back(0x01);     // QTYPE = A
    packet.push_back(0x00);
    packet.push_back(0x01);     // QCLASS = IN

    UdpProbeResponse response = UdpDiscoveryHelper::SendReceive(ipAddressNbo, 5355, packet, 1000);
    if (!response.responded || response.bytes.size() < 12)
    {
        AppendNote(notes, notesLength, "LLMNR forward query no response for " + query + ".");
        return false;
    }

    const unsigned char* data = response.bytes.data();
    int length = static_cast<int>(response.bytes.size());
    int answerCount = (data[6] << 8) | data[7];
    if (answerCount <= 0)
    {
        AppendNote(notes, notesLength, "LLMNR forward query returned no answers for " + query + ".");
        return false;
    }

    int offset = 12;
    ReadDnsName(data, length, offset);
    offset += 4; // QTYPE + QCLASS

    for (int index = 0; index < answerCount && offset + 10 <= length; ++index)
    {
        ReadDnsName(data, length, offset);
        int type = (data[offset] << 8) | data[offset + 1];
        offset += 2;
        offset += 2; // CLASS
        offset += 4; // TTL
        int rdLength = (data[offset] << 8) | data[offset + 1];
        offset += 2;

        if (type == 0x0001 && rdLength == 4 && offset + 4 <= length)
        {
            uint32_t answerNbo = 0;
            std::memcpy(&answerNbo, data + offset, 4);
            if (answerNbo == ipAddressNbo)
            {
                confirmedName = query;
                return true;
            }
        }

        offset += rdLength;
    }

    AppendNote(notes, notesLength, "LLMNR forward query for " + query + " did not match this address.");
    return false;
}

std::string NameResolver::ExtractHostFromUrl(const std::string& url)
{
    std::string text = TrimControlChars(url);
    if (text.empty())
    {
        return "";
    }

    size_t start = 0;
    size_t scheme = text.find("://");
    if (scheme != std::string::npos)
    {
        start = scheme + 3;
    }
    else if (text.rfind("//", 0) == 0)
    {
        start = 2;
    }

    size_t end = start;
    while (end < text.size())
    {
        char ch = text[end];
        if (ch == '/' || ch == ':' || ch == '?' || ch == '#')
        {
            break;
        }

        ++end;
    }

    std::string host = StripTrailingDot(text.substr(start, end - start));
    size_t at = host.rfind('@');
    if (at != std::string::npos)
    {
        host = host.substr(at + 1);
    }

    if (!LooksLikeHostNameToken(host) || LooksLikeIpv4(host))
    {
        return "";
    }

    return host;
}

bool NameResolver::IsLikelyHostName(const std::string& name)
{
    return LooksLikeHostNameToken(name);
}

std::string NameResolver::NormalizeHostName(const std::string& name)
{
    return StripTrailingDot(TrimControlChars(name));
}
