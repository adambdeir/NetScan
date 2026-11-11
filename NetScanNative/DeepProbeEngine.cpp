#include "DeepProbeEngine.h"

#include "IpRangeHelper.h"
#include "ManufacturerResolver.h"
#include "NameResolver.h"
#include "ServiceProbeHelper.h"
#include "SnmpHelper.h"
#include "UdpDiscoveryHelper.h"

#include "NativeLogger.h"

#include <WinSock2.h>
#include <WS2tcpip.h>
#include <algorithm>
#include <cctype>
#include <cstring>
#include <mutex>
#include <sstream>
#include <string>
#include <thread>
#include <vector>

namespace
{
    // ---- Name resolution priority ranks (higher wins) -------------------------------------------
    constexpr int RankSnmpName = 10;
    constexpr int RankReverseDns = 9;
    constexpr int RankNetBios = 8;
    constexpr int RankMdns = 7;
    constexpr int RankLlmnr = 6;
    constexpr int RankWsDiscovery = 5;
    constexpr int RankSsdp = 4;
    constexpr int RankHttpTitle = 3;
    constexpr int RankTls = 2;

    // ---- Manufacturer priority ranks (higher wins) ----------------------------------------------
    constexpr int RankMfgSnmp = 8;
    constexpr int RankMfgSsdp = 7;
    constexpr int RankMfgWsd = 6;
    constexpr int RankMfgHttp = 5;
    constexpr int RankMfgMdns = 4;
    constexpr int RankMfgTls = 3;
    constexpr int RankMfgMacOui = 2;

    struct IdentityState
    {
        int nameRank = 0;
        int manufacturerRank = 0;
    };

    // Shared by every probe thread for one host. The mutex covers asset field writes only.
    // Network I/O stays outside the lock so the probes actually overlap.
    // recursive because TrySetName appends a note while it already holds the lock.
    struct ProbeGate
    {
        std::recursive_mutex mutex;
        IdentityState state;
    };

    template <typename TFunc>
    void WithGate(ProbeGate& gate, TFunc&& func)
    {
        std::lock_guard<std::recursive_mutex> lock(gate.mutex);
        func();
    }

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

    int BufferLength(const char* buffer, int bufferSize)
    {
        int length = 0;
        while (length < bufferSize && buffer[length] != '\0')
        {
            ++length;
        }

        return length;
    }

    void AppendDiscoveryNote(NativeDiscoveredAsset& asset, ProbeGate& gate, const std::string& fragment)
    {
        if (fragment.empty())
        {
            return;
        }

        std::lock_guard<std::recursive_mutex> lock(gate.mutex);

        int currentLength = BufferLength(asset.discoveryNotes, static_cast<int>(sizeof(asset.discoveryNotes)));
        std::string current(asset.discoveryNotes, static_cast<size_t>(currentLength));
        std::string combined = current.empty() ? fragment : current + " | " + fragment;
        SetText(asset.discoveryNotes, static_cast<int>(sizeof(asset.discoveryNotes)), combined);
    }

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
        return start == std::string::npos ? std::string() : value.substr(start, end - start + 1);
    }

    bool IsUsableName(const std::string& name)
    {
        return !name.empty() && std::any_of(name.begin(), name.end(),
            [](unsigned char value) { return std::isalpha(value) != 0; });
    }

    bool IsPortOpen(const NativeDiscoveredAsset& asset, int port)
    {
        for (int index = 0; index < asset.portCount; ++index)
        {
            if (asset.ports[index].port == port && asset.ports[index].state == PORT_STATE_OPEN)
            {
                return true;
            }
        }

        return false;
    }

    void TrySetName(
        NativeDiscoveredAsset& asset,
        ProbeGate& gate,
        int rank,
        const std::string& name,
        const std::string& source)
    {
        std::string cleaned = Trim(name);
        if (!IsUsableName(cleaned))
        {
            return;
        }

        std::lock_guard<std::recursive_mutex> lock(gate.mutex);

        // Never overwrite a stronger name with a weaker one. Rank, not finish order, decides the winner
        // because these probes now return in whatever order the network answers.
        if (rank <= gate.state.nameRank)
        {
            AppendDiscoveryNote(asset, gate, source + " also reported name: " + cleaned);
            return;
        }

        gate.state.nameRank = rank;
        SetText(asset.resolvedName, static_cast<int>(sizeof(asset.resolvedName)), cleaned);
        SetText(asset.nameSource, static_cast<int>(sizeof(asset.nameSource)), source);
    }

    void TrySetManufacturer(
        NativeDiscoveredAsset& asset,
        ProbeGate& gate,
        int rank,
        const std::string& manufacturer,
        const std::string& source)
    {
        std::string cleaned = Trim(manufacturer);
        if (cleaned.empty())
        {
            return;
        }

        std::lock_guard<std::recursive_mutex> lock(gate.mutex);

        if (rank <= gate.state.manufacturerRank)
        {
            return;
        }

        gate.state.manufacturerRank = rank;
        SetText(asset.manufacturer, static_cast<int>(sizeof(asset.manufacturer)), cleaned);
        SetText(asset.manufacturerSource, static_cast<int>(sizeof(asset.manufacturerSource)), source);

        // Vendor mirrors manufacturer so both managed columns stay populated.
        SetText(asset.vendor, static_cast<int>(sizeof(asset.vendor)), cleaned);
    }

    // Extracts the inner text of the first <tag>...</tag> occurrence (case-insensitive tag match).
    std::string ExtractXmlValue(const std::string& xml, const std::string& tag)
    {
        std::string loweredXml = ToLower(xml);
        std::string openTag = "<" + ToLower(tag);
        size_t openStart = loweredXml.find(openTag);
        if (openStart == std::string::npos)
        {
            return "";
        }

        size_t openEnd = loweredXml.find('>', openStart);
        if (openEnd == std::string::npos)
        {
            return "";
        }

        std::string closeTag = "</" + ToLower(tag) + ">";
        size_t closeStart = loweredXml.find(closeTag, openEnd);
        if (closeStart == std::string::npos)
        {
            return "";
        }

        return Trim(xml.substr(openEnd + 1, closeStart - openEnd - 1));
    }

    std::string ExtractHttpHeaderValue(const std::string& text, const std::string& headerLower)
    {
        std::istringstream reader(text);
        std::string line;
        while (std::getline(reader, line))
        {
            std::string lowered = ToLower(line);
            if (lowered.rfind(headerLower, 0) == 0)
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

    // Detects a manufacturer keyword inside an arbitrary text blob (HTTP/SNMP/SSDP/WSD).
    std::string DetectVendorKeyword(const std::string& loweredText)
    {
        static const std::pair<const char*, const char*> keywords[] =
        {
            { "cisco", "Cisco" }, { "meraki", "Cisco Meraki" }, { "fortinet", "Fortinet" },
            { "fortigate", "Fortinet" }, { "sonicwall", "SonicWall" }, { "palo alto", "Palo Alto Networks" },
            { "ubiquiti", "Ubiquiti" }, { "unifi", "Ubiquiti" }, { "mikrotik", "MikroTik" },
            { "aruba", "Aruba" }, { "juniper", "Juniper" }, { "hewlett", "Hewlett Packard" },
            { "hp laserjet", "HP" }, { "hpe", "Hewlett Packard Enterprise" }, { "netgear", "Netgear" },
            { "tp-link", "TP-Link" }, { "tplink", "TP-Link" }, { "d-link", "D-Link" },
            { "dlink", "D-Link" }, { "synology", "Synology" }, { "qnap", "QNAP" },
            { "brother", "Brother" }, { "canon", "Canon" }, { "epson", "Epson" },
            { "xerox", "Xerox" }, { "lexmark", "Lexmark" }, { "hikvision", "Hikvision" },
            { "dahua", "Dahua" }, { "axis", "Axis Communications" }, { "vmware", "VMware" },
            { "microsoft-iis", "Microsoft" }, { "apache", "Apache" }, { "nginx", "nginx" },
            { "apple", "Apple" }, { "dell", "Dell" }
        };

        for (const auto& keyword : keywords)
        {
            if (loweredText.find(keyword.first) != std::string::npos)
            {
                return keyword.second;
            }
        }

        return "";
    }

    // Minimal raw HTTP GET used to fetch an SSDP LOCATION device-description XML document.
    std::string FetchHttpBody(const std::string& host, int port, const std::string& path, int timeoutMs)
    {
        std::string body;

        addrinfo hints{};
        hints.ai_family = AF_INET;
        hints.ai_socktype = SOCK_STREAM;

        addrinfo* addressInfo = nullptr;
        std::string portText = std::to_string(port);
        if (getaddrinfo(host.c_str(), portText.c_str(), &hints, &addressInfo) != 0 || addressInfo == nullptr)
        {
            return body;
        }

        SOCKET socketHandle = socket(addressInfo->ai_family, addressInfo->ai_socktype, addressInfo->ai_protocol);
        if (socketHandle == INVALID_SOCKET)
        {
            freeaddrinfo(addressInfo);
            return body;
        }

        DWORD receiveTimeout = static_cast<DWORD>(timeoutMs);
        setsockopt(socketHandle, SOL_SOCKET, SO_RCVTIMEO, reinterpret_cast<const char*>(&receiveTimeout), sizeof(receiveTimeout));

        if (connect(socketHandle, addressInfo->ai_addr, static_cast<int>(addressInfo->ai_addrlen)) == 0)
        {
            std::string request =
                "GET " + (path.empty() ? "/" : path) + " HTTP/1.1\r\n"
                "Host: " + host + "\r\n"
                "User-Agent: NetScan/1.0\r\n"
                "Connection: close\r\n\r\n";

            if (send(socketHandle, request.c_str(), static_cast<int>(request.size()), 0) != SOCKET_ERROR)
            {
                char buffer[2048];
                for (int reads = 0; reads < 8; ++reads)
                {
                    int received = recv(socketHandle, buffer, static_cast<int>(sizeof(buffer)), 0);
                    if (received <= 0)
                    {
                        break;
                    }

                    body.append(buffer, received);
                    if (body.size() > 32768)
                    {
                        break;
                    }
                }
            }
        }

        closesocket(socketHandle);
        freeaddrinfo(addressInfo);
        return body;
    }

    // Splits an "http://host:port/path" SSDP LOCATION URL into pieces.
    bool ParseHttpUrl(const std::string& url, std::string& host, int& port, std::string& path)
    {
        std::string working = url;
        std::string lowered = ToLower(working);
        if (lowered.rfind("http://", 0) != 0)
        {
            return false; // HTTPS device descriptions are skipped in this phase.
        }

        working = working.substr(7);
        size_t slash = working.find('/');
        std::string authority = slash == std::string::npos ? working : working.substr(0, slash);
        path = slash == std::string::npos ? "/" : working.substr(slash);

        size_t colon = authority.find(':');
        if (colon == std::string::npos)
        {
            host = authority;
            port = 80;
        }
        else
        {
            host = authority.substr(0, colon);
            port = std::atoi(authority.substr(colon + 1).c_str());
            if (port <= 0 || port > 65535)
            {
                port = 80;
            }
        }

        return !host.empty();
    }

    // ---- Individual probes ----------------------------------------------------------------------

    void RunSnmp(NativeDiscoveredAsset& asset, const NativeScanOptions& options, ProbeGate& gate)
    {
        SnmpProbeResult snmp = SnmpHelper::ProbeSystemInfo(
            asset.ipAddressNbo,
            options.snmpCommunity,
            std::max(250, options.snmpTimeoutMs));

        if (!snmp.responded)
        {
            return;
        }

        WithGate(gate, [&]() { asset.isAlive = 1; });

        if (!snmp.sysName.empty())
        {
            SetText(asset.snmpSysName, static_cast<int>(sizeof(asset.snmpSysName)), snmp.sysName);
            TrySetName(asset, gate, RankSnmpName, snmp.sysName, "SNMP sysName");
        }

        if (!snmp.sysDescr.empty())
        {
            SetText(asset.snmpSysDescr, static_cast<int>(sizeof(asset.snmpSysDescr)), snmp.sysDescr);
            AppendDiscoveryNote(asset, gate, "SNMP sysDescr: " + snmp.sysDescr);

            std::string vendor = DetectVendorKeyword(ToLower(snmp.sysDescr));
            if (!vendor.empty())
            {
                TrySetManufacturer(asset, gate, RankMfgSnmp, vendor, "SNMP sysDescr");
            }

            // sysDescr commonly carries OS / firmware version text.
            WithGate(gate, [&]()
            {
                if (asset.firmwareOrOs[0] == '\0')
                {
                    SetText(asset.firmwareOrOs, static_cast<int>(sizeof(asset.firmwareOrOs)), snmp.sysDescr);
                }
            });
        }

        if (!snmp.sysObjectId.empty())
        {
            SetText(asset.snmpSysObjectId, static_cast<int>(sizeof(asset.snmpSysObjectId)), snmp.sysObjectId);
            AppendDiscoveryNote(asset, gate, "SNMP sysObjectID: " + snmp.sysObjectId);
        }

        if (!snmp.sysLocation.empty())
        {
            AppendDiscoveryNote(asset, gate, "SNMP sysLocation: " + snmp.sysLocation);
        }

        if (!snmp.sysContact.empty())
        {
            AppendDiscoveryNote(asset, gate, "SNMP sysContact: " + snmp.sysContact);
        }
    }

    void RunSsdp(NativeDiscoveredAsset& asset, const NativeScanOptions& options, ProbeGate& gate)
    {
        std::string ipText = IpRangeHelper::ToString(asset.ipAddressNbo);
        std::string mSearch =
            "M-SEARCH * HTTP/1.1\r\n"
            "HOST: 239.255.255.250:1900\r\n"
            "MAN: \"ssdp:discover\"\r\n"
            "MX: 1\r\n"
            "ST: ssdp:all\r\n\r\n";

        UdpProbeResponse response = UdpDiscoveryHelper::SendReceiveText(
            asset.ipAddressNbo, 1900, mSearch, std::max(250, options.udpDiscoveryTimeoutMs));

        if (!response.responded)
        {
            AppendDiscoveryNote(asset, gate, "SSDP no response (UDP 1900).");
            return;
        }

        WithGate(gate, [&]() { asset.isAlive = 1; });
        std::string text = UdpDiscoveryHelper::ResponseAsText(response);

        std::string server = ExtractHttpHeaderValue(text, "server:");
        std::string location = ExtractHttpHeaderValue(text, "location:");

        if (!server.empty())
        {
            AppendDiscoveryNote(asset, gate, "SSDP SERVER: " + server);
            std::string vendor = DetectVendorKeyword(ToLower(server));
            if (!vendor.empty())
            {
                TrySetManufacturer(asset, gate, RankMfgSsdp, vendor, "SSDP");
            }
        }

        if (location.empty())
        {
            return;
        }

        AppendDiscoveryNote(asset, gate, "SSDP LOCATION: " + location);

        std::string host;
        int port = 80;
        std::string path;
        if (!ParseHttpUrl(location, host, port, path))
        {
            return;
        }

        std::string xml = FetchHttpBody(host, port, path, std::max(500, options.nameProbeTimeoutMs));
        if (xml.empty())
        {
            return;
        }

        std::string friendlyName = ExtractXmlValue(xml, "friendlyName");
        std::string manufacturer = ExtractXmlValue(xml, "manufacturer");
        std::string modelName = ExtractXmlValue(xml, "modelName");
        std::string modelNumber = ExtractXmlValue(xml, "modelNumber");

        if (!friendlyName.empty())
        {
            TrySetName(asset, gate, RankSsdp, friendlyName, "SSDP friendlyName");
        }

        if (!manufacturer.empty())
        {
            TrySetManufacturer(asset, gate, RankMfgSsdp, manufacturer, "SSDP");
        }

        std::string model = modelName;
        if (!modelNumber.empty())
        {
            model = model.empty() ? modelNumber : model + " " + modelNumber;
        }

        if (!model.empty())
        {
            WithGate(gate, [&]()
            {
                if (asset.model[0] == '\0')
                {
                    SetText(asset.model, static_cast<int>(sizeof(asset.model)), model);
                }
            });
        }
    }

    void RunWsDiscovery(NativeDiscoveredAsset& asset, const NativeScanOptions& options, ProbeGate& gate)
    {
        std::string probe =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
            "<soap:Envelope "
            "xmlns:soap=\"http://www.w3.org/2003/05/soap-envelope\" "
            "xmlns:wsa=\"http://schemas.xmlsoap.org/ws/2004/08/addressing\" "
            "xmlns:wsd=\"http://schemas.xmlsoap.org/ws/2005/04/discovery\">"
            "<soap:Header>"
            "<wsa:To>urn:schemas-xmlsoap-org:ws:2005:04:discovery</wsa:To>"
            "<wsa:Action>http://schemas.xmlsoap.org/ws/2005/04/discovery/Probe</wsa:Action>"
            "<wsa:MessageID>urn:uuid:netscan-deep-probe-0001</wsa:MessageID>"
            "</soap:Header>"
            "<soap:Body><wsd:Probe/></soap:Body>"
            "</soap:Envelope>";

        UdpProbeResponse response = UdpDiscoveryHelper::SendReceiveText(
            asset.ipAddressNbo, 3702, probe, std::max(250, options.udpDiscoveryTimeoutMs));

        if (!response.responded)
        {
            AppendDiscoveryNote(asset, gate, "WS-Discovery no response (UDP 3702).");
            return;
        }

        WithGate(gate, [&]() { asset.isAlive = 1; });
        std::string xml = UdpDiscoveryHelper::ResponseAsText(response);

        std::string types = ExtractXmlValue(xml, "wsd:Types");
        if (types.empty())
        {
            types = ExtractXmlValue(xml, "d:Types");
        }

        std::string scopes = ExtractXmlValue(xml, "wsd:Scopes");
        if (scopes.empty())
        {
            scopes = ExtractXmlValue(xml, "d:Scopes");
        }

        if (!types.empty())
        {
            AppendDiscoveryNote(asset, gate, "WS-Discovery Types: " + types);
        }

        if (!scopes.empty())
        {
            AppendDiscoveryNote(asset, gate, "WS-Discovery Scopes: " + scopes);
        }

        std::string vendor = DetectVendorKeyword(ToLower(xml));
        if (!vendor.empty())
        {
            TrySetManufacturer(asset, gate, RankMfgWsd, vendor, "WS-Discovery");
        }
    }

    void RunHttp(NativeDiscoveredAsset& asset, const NativeScanOptions& options, ProbeGate& gate)
    {
        const int httpPorts[] = { 80, 8080, 8000, 8008 };
        for (int port : httpPorts)
        {
            if (!IsPortOpen(asset, port))
            {
                continue;
            }

            HttpInspectionResult http = ServiceProbeHelper::InspectHttp(
                asset.ipAddressNbo, port, std::max(300, options.nameProbeTimeoutMs));

            if (!http.responded)
            {
                continue;
            }

            std::string combined = ToLower(http.statusLine + " " + http.serverHeader + " " +
                                            http.wwwAuthenticate + " " + http.title);

            if (!http.serverHeader.empty())
            {
                SetText(asset.httpServerHeader, static_cast<int>(sizeof(asset.httpServerHeader)), http.serverHeader);
                AppendDiscoveryNote(asset, gate, "HTTP Server: " + http.serverHeader);
            }

            if (!http.wwwAuthenticate.empty())
            {
                AppendDiscoveryNote(asset, gate, "HTTP WWW-Authenticate: " + http.wwwAuthenticate);
            }

            if (!http.location.empty())
            {
                AppendDiscoveryNote(asset, gate, "HTTP Location: " + http.location);
            }

            if (!http.title.empty())
            {
                SetText(asset.httpTitle, static_cast<int>(sizeof(asset.httpTitle)), http.title);
                AppendDiscoveryNote(asset, gate, "HTTP Title: " + http.title);
                TrySetName(asset, gate, RankHttpTitle, http.title, "HTTP Title");
            }

            std::string vendor = DetectVendorKeyword(combined);
            if (!vendor.empty())
            {
                TrySetManufacturer(asset, gate, RankMfgHttp, vendor, "HTTP Header");
            }

            // One useful HTTP port is enough for identity; avoid extra round trips.
            break;
        }
    }

    void RunTls(NativeDiscoveredAsset& asset, const NativeScanOptions& options, ProbeGate& gate)
    {
        const int tlsPorts[] = { 443, 8443 };
        for (int port : tlsPorts)
        {
            if (!IsPortOpen(asset, port))
            {
                continue;
            }

            TlsCertificateResult tls = ServiceProbeHelper::InspectTlsCertificate(
                asset.ipAddressNbo, port, std::max(300, options.nameProbeTimeoutMs));

            if (!tls.responded)
            {
                AppendDiscoveryNote(asset, gate, "TLS certificate inspection deferred (port " + std::to_string(port) + " open).");
                continue;
            }

            if (!tls.commonName.empty())
            {
                TrySetName(asset, gate, RankTls, tls.commonName, "TLS Certificate");
            }

            if (!tls.subjectAltName.empty())
            {
                AppendDiscoveryNote(asset, gate, "TLS SAN: " + tls.subjectAltName);
            }
        }
    }
}

void DeepProbeEngine::ResolveDeviceIdentity(NativeDiscoveredAsset& asset, const NativeScanOptions& options)
{
    ProbeGate gate;

    // Seed the manufacturer rank from the ARP/OUI baseline the engine already set, so stronger
    // sources can override it but a weaker source never clears a good OUI match.
    if (asset.manufacturerSource[0] != '\0' && asset.manufacturer[0] != '\0')
    {
        gate.state.manufacturerRank = RankMfgMacOui;
    }

    // Seed the name rank from any name the engine already discovered (e.g. NetBIOS from a prior pass).
    if (asset.resolvedName[0] != '\0')
    {
        gate.state.nameRank = 1;
    }

    std::vector<std::thread> workers;

    // Each probe blocks on its own socket timeout. Running them on separate threads makes the host
    // pay the slowest timeout, not the sum. Workers are joined before this function returns, so the
    // asset reference stays valid for the whole call.
    auto launch = [&](auto&& probe)
    {
        workers.emplace_back([&asset, &gate, &options, probe]()
        {
            try
            {
                probe(asset, options, gate);
            }
            catch (const std::exception& ex)
            {
                NativeLogger::Error(std::string("Deep probe worker failed. ") + ex.what());
            }
            catch (...)
            {
                NativeLogger::Error("Deep probe worker failed with an unknown exception.");
            }
        });
    };

    auto joinWorkers = [&]()
    {
        for (std::thread& worker : workers)
        {
            if (worker.joinable())
            {
                worker.join();
            }
        }

        workers.clear();
    };

    // UDP liveness probes can mark a silent, ICMP-blocked host as online. They do not need TCP results.
    if (options.useSnmp == 1)
    {
        launch([](NativeDiscoveredAsset& probeAsset, const NativeScanOptions& probeOptions, ProbeGate& probeGate)
        {
            RunSnmp(probeAsset, probeOptions, probeGate);
        });
    }

    if (options.useSsdp == 1)
    {
        launch([](NativeDiscoveredAsset& probeAsset, const NativeScanOptions& probeOptions, ProbeGate& probeGate)
        {
            RunSsdp(probeAsset, probeOptions, probeGate);
        });
    }

    if (options.useWsDiscovery == 1)
    {
        launch([](NativeDiscoveredAsset& probeAsset, const NativeScanOptions& probeOptions, ProbeGate& probeGate)
        {
            RunWsDiscovery(probeAsset, probeOptions, probeGate);
        });
    }

    joinWorkers();

    // Name probes are only useful once something has already shown the host is online.
    if (asset.isAlive != 1)
    {
        return;
    }

    auto launchName = [&](auto&& probe)
    {
        workers.emplace_back([&asset, &gate, probe]()
        {
            try
            {
                probe(asset, gate);
            }
            catch (const std::exception& ex)
            {
                NativeLogger::Error(std::string("Name probe worker failed. ") + ex.what());
            }
            catch (...)
            {
                NativeLogger::Error("Name probe worker failed with an unknown exception.");
            }
        });
    };

    if (options.useReverseDns == 1)
    {
        launchName([](NativeDiscoveredAsset& probeAsset, ProbeGate& probeGate)
        {
            // Notes go to a private buffer. Several name probes run at once and must not share
            // discoveryNotes until the locked append below.
            char hostBuffer[256]{};
            char localNotes[1024]{};
            bool found = NameResolver::TryReverseDnsName(
                probeAsset.ipAddressNbo, hostBuffer, sizeof(hostBuffer),
                localNotes, static_cast<int>(sizeof(localNotes)));

            if (localNotes[0] != '\0')
            {
                AppendDiscoveryNote(probeAsset, probeGate, localNotes);
            }

            if (found)
            {
                WithGate(probeGate, [&]()
                {
                    SetText(probeAsset.hostName, static_cast<int>(sizeof(probeAsset.hostName)), hostBuffer);
                });
                TrySetName(probeAsset, probeGate, RankReverseDns, hostBuffer, "Reverse DNS");
            }
        });
    }

    if (options.useNetBios == 1)
    {
        launchName([](NativeDiscoveredAsset& probeAsset, ProbeGate& probeGate)
        {
            char nbBuffer[256]{};
            char localNotes[1024]{};
            bool found = NameResolver::TryNetBiosNodeStatus(
                probeAsset.ipAddressNbo, nbBuffer, sizeof(nbBuffer),
                localNotes, static_cast<int>(sizeof(localNotes)));

            if (localNotes[0] != '\0')
            {
                AppendDiscoveryNote(probeAsset, probeGate, localNotes);
            }

            if (found)
            {
                WithGate(probeGate, [&]()
                {
                    SetText(probeAsset.netBiosName, static_cast<int>(sizeof(probeAsset.netBiosName)), nbBuffer);
                });
                TrySetName(probeAsset, probeGate, RankNetBios, nbBuffer, "NetBIOS");
            }
        });
    }

    if (options.useMdns == 1)
    {
        launchName([](NativeDiscoveredAsset& probeAsset, ProbeGate& probeGate)
        {
            char mdnsBuffer[256]{};
            char localNotes[1024]{};
            bool found = NameResolver::TryMdnsDiscovery(
                probeAsset.ipAddressNbo, mdnsBuffer, sizeof(mdnsBuffer),
                localNotes, static_cast<int>(sizeof(localNotes)));

            if (localNotes[0] != '\0')
            {
                AppendDiscoveryNote(probeAsset, probeGate, localNotes);
            }

            if (found)
            {
                WithGate(probeGate, [&]() { probeAsset.isAlive = 1; });
                TrySetName(probeAsset, probeGate, RankMdns, mdnsBuffer, "mDNS");
            }
        });
    }

    if (options.useLlmnR == 1)
    {
        launchName([](NativeDiscoveredAsset& probeAsset, ProbeGate& probeGate)
        {
            char llmnrBuffer[256]{};
            char localNotes[1024]{};
            bool found = NameResolver::TryLlmnRDiscovery(
                probeAsset.ipAddressNbo, llmnrBuffer, sizeof(llmnrBuffer),
                localNotes, static_cast<int>(sizeof(localNotes)));

            if (localNotes[0] != '\0')
            {
                AppendDiscoveryNote(probeAsset, probeGate, localNotes);
            }

            if (found)
            {
                TrySetName(probeAsset, probeGate, RankLlmnr, llmnrBuffer, "LLMNR");
            }
        });
    }

    if (options.useHttpInspection == 1)
    {
        launch([&](NativeDiscoveredAsset& probeAsset, const NativeScanOptions& probeOptions, ProbeGate& probeGate)
        {
            RunHttp(probeAsset, probeOptions, probeGate);
        });
    }

    if (options.useTlsCertificateInspection == 1)
    {
        launch([&](NativeDiscoveredAsset& probeAsset, const NativeScanOptions& probeOptions, ProbeGate& probeGate)
        {
            RunTls(probeAsset, probeOptions, probeGate);
        });
    }

    joinWorkers();
}

void DeepProbeEngine::ClassifyDeviceType(NativeDiscoveredAsset& asset)
{
    bool port22 = IsPortOpen(asset, 22);
    bool port135 = IsPortOpen(asset, 135);
    bool port445 = IsPortOpen(asset, 445);
    bool port554 = IsPortOpen(asset, 554);
    bool port3389 = IsPortOpen(asset, 3389);

    // Combine all discovered text so heuristics can see banners, SNMP, HTTP, SSDP, and mDNS hints.
    std::string banners;
    for (int index = 0; index < asset.portCount; ++index)
    {
        banners += asset.ports[index].banner;
        banners += " ";
    }

    std::string combined = ToLower(
        banners + " " + asset.firmwareOrOs + " " + asset.discoveryNotes + " " +
        asset.resolvedName + " " + asset.manufacturer + " " + asset.model);

    auto contains = [&combined](const char* needle)
    {
        return combined.find(needle) != std::string::npos;
    };

    std::string deviceType = "Unknown";

    if (contains("synology") || contains("qnap"))
    {
        deviceType = "NAS";
    }
    else if (port554 || contains("camera") || contains("hikvision") || contains("dahua") ||
             contains("axis") || contains("rtsp") || contains("onvif"))
    {
        deviceType = "Camera / NVR";
    }
    else if (contains("printer") || contains("laserjet") || contains("brother") || contains("canon") ||
             contains("epson") || contains("xerox") || contains("lexmark") || contains("ipp"))
    {
        deviceType = "Printer";
    }
    else if (contains("cisco") || contains("fortinet") || contains("fortigate") || contains("sonicwall") ||
             contains("ubiquiti") || contains("unifi") || contains("mikrotik") || contains("aruba") ||
             contains("juniper") || contains("palo alto"))
    {
        deviceType = "Network Device";
    }
    else if (contains("airplay") || contains("raop") || (contains("apple") && contains(".local")))
    {
        deviceType = "Apple Device";
    }
    else if (contains("mediarenderer") || contains("tv"))
    {
        deviceType = "Media Device";
    }
    else if (port445 || port135)
    {
        deviceType = "Windows Computer / Server";
    }
    else if (port3389)
    {
        deviceType = "Windows / RDP Host";
    }
    else if (port22 && contains("openssh"))
    {
        deviceType = "Linux / Unix / Network Device";
    }

    SetText(asset.deviceType, static_cast<int>(sizeof(asset.deviceType)), deviceType);
}
