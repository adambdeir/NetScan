#include "ServiceFingerprinter.h"

#include <algorithm>
#include <cctype>
#include <cstring>
#include <string>

namespace
{
    struct Signature
    {
        const char* needle;
        const char* product;
        const char* deviceType;
    };

    // Substring matches against the combined banner / HTTP / SNMP / SSH text. Longer or more
    // specific products are listed before generic vendor words so "hikvision" wins over a vague hit.
    const Signature kSignatures[] =
    {
        { "openssh", "OpenSSH", "" },
        { "dropbear", "Dropbear SSH", "" },
        { "microsoft-iis", "Microsoft IIS", "Windows Computer / Server" },
        { "microsoft-httpapi", "Microsoft HTTPAPI", "Windows Computer / Server" },
        { "nginx", "nginx", "" },
        { "apache", "Apache httpd", "" },
        { "lighttpd", "lighttpd", "" },
        { "hikvision", "Hikvision", "Camera / NVR" },
        { "dahua", "Dahua", "Camera / NVR" },
        { "app-webs", "Axis camera", "Camera / NVR" },
        { "axis", "Axis", "Camera / NVR" },
        { "ubnt", "Ubiquiti", "Network Device" },
        { "ubiquiti", "Ubiquiti", "Network Device" },
        { "unifi", "Ubiquiti UniFi", "Network Device" },
        { "mikrotik", "MikroTik", "Network Device" },
        { "routeros", "MikroTik RouterOS", "Network Device" },
        { "fortigate", "FortiGate", "Network Device" },
        { "fortinet", "Fortinet", "Network Device" },
        { "sonicwall", "SonicWall", "Network Device" },
        { "cisco", "Cisco", "Network Device" },
        { "synology", "Synology", "NAS" },
        { "qnap", "QNAP", "NAS" },
        { "laserjet", "HP LaserJet", "Printer" },
        { "brother", "Brother", "Printer" },
        { "canon", "Canon", "Printer" },
        { "epson", "Epson", "Printer" },
        { "xerox", "Xerox", "Printer" },
        { "lexmark", "Lexmark", "Printer" },
        { "yealink", "Yealink", "VoIP Phone" },
        { "polycom", "Polycom", "VoIP Phone" },
        { "idrac", "Dell iDRAC", "Management Controller" },
        { "integrated lights-out", "HPE iLO", "Management Controller" },
        { "vmware", "VMware", "Hypervisor" },
        { "esxi", "VMware ESXi", "Hypervisor" },
    };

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

    std::string ToLower(const std::string& value)
    {
        std::string lowered = value;
        std::transform(lowered.begin(), lowered.end(), lowered.begin(),
            [](unsigned char ch) { return static_cast<char>(std::tolower(ch)); });
        return lowered;
    }

    void AppendNote(NativeDiscoveredAsset& asset, const std::string& fragment)
    {
        if (fragment.empty())
        {
            return;
        }

        int currentLength = BufferLength(asset.discoveryNotes, static_cast<int>(sizeof(asset.discoveryNotes)));
        std::string current(asset.discoveryNotes, static_cast<size_t>(currentLength));
        std::string combined = current.empty() ? fragment : current + " | " + fragment;
        SetText(asset.discoveryNotes, static_cast<int>(sizeof(asset.discoveryNotes)), combined);
    }
}

void ServiceFingerprinter::Apply(NativeDiscoveredAsset& asset)
{
    std::string combined;
    combined.reserve(1024);
    for (int index = 0; index < asset.portCount; ++index)
    {
        combined += asset.ports[index].banner;
        combined += ' ';
        combined += asset.ports[index].serviceName;
        combined += ' ';
    }

    combined += asset.httpServerHeader;
    combined += ' ';
    combined += asset.httpTitle;
    combined += ' ';
    combined += asset.sshBanner;
    combined += ' ';
    combined += asset.snmpSysDescr;
    combined += ' ';
    combined += asset.firmwareOrOs;
    combined += ' ';
    combined += asset.manufacturer;
    combined += ' ';
    combined += asset.discoveryNotes;

    std::string lowered = ToLower(combined);
    std::string products;
    std::string deviceType;
    int matches = 0;

    for (const Signature& signature : kSignatures)
    {
        if (lowered.find(signature.needle) == std::string::npos)
        {
            continue;
        }

        if (!products.empty() && products.find(signature.product) != std::string::npos)
        {
            continue;
        }

        if (!products.empty())
        {
            products += ", ";
        }

        products += signature.product;
        if (deviceType.empty() && signature.deviceType[0] != '\0')
        {
            deviceType = signature.deviceType;
        }

        if (++matches >= 6)
        {
            break;
        }
    }

    if (products.empty())
    {
        return;
    }

    AppendNote(asset, "Service fingerprint: " + products);

    if (asset.model[0] == '\0')
    {
        SetText(asset.model, static_cast<int>(sizeof(asset.model)), products);
    }

    bool typeMissing = asset.deviceType[0] == '\0' || std::strcmp(asset.deviceType, "Unknown") == 0;
    if (typeMissing && !deviceType.empty())
    {
        SetText(asset.deviceType, static_cast<int>(sizeof(asset.deviceType)), deviceType);
    }
}
