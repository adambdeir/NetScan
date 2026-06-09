#include "ScannerEngine.h"

#include "ArpHelper.h"
#include "DeepProbeEngine.h"
#include "IcmpHelper.h"
#include "IpRangeHelper.h"
#include "ManufacturerResolver.h"
#include "NameResolver.h"
#include "NativeLogger.h"
#include "TcpScanner.h"

#include <algorithm>
#include <chrono>
#include <cstring>
#include <mutex>
#include <sstream>
#include <thread>

ScannerEngine::ScannerEngine(
    const NativeScanOptions& options,
    NativeProgressCallback progressCallback,
    NativeAssetCallback assetCallback,
    std::atomic<bool>& cancelRequested)
    : options_(options),
      progressCallback_(progressCallback),
      assetCallback_(assetCallback),
      cancelRequested_(cancelRequested)
{
}

int ScannerEngine::Run()
{
    ParsedIpRange range = IpRangeHelper::ParseTargets(options_.subnetCidr);
    if (!range.isValid)
    {
        NativeLogger::Error(range.errorMessage);
        return -3;
    }

    std::ostringstream startMessage;
    startMessage << "Native scan range parsed. Hosts=" << range.hostAddressesNbo.size()
                 << ", DeepProbe=" << (options_.useDeepProbe == 1 ? "On" : "Off");
    NativeLogger::Info(startMessage.str());
    ReportProgress(0, "Native scanner initialized.");

    std::atomic<size_t> nextIndex{ 0 };
    std::atomic<size_t> completed{ 0 };
    std::atomic<size_t> reported{ 0 };
    size_t hostCount = range.hostAddressesNbo.size();
    int requestedWorkers = options_.maxWorkerThreads <= 0 ? 16 : options_.maxWorkerThreads;
    size_t workerLimit = static_cast<size_t>(std::max(1, std::min(requestedWorkers, 128)));
    size_t workerCount = std::min(workerLimit, hostCount);

    std::mutex callbackMutex;
    std::vector<std::thread> workers;

    for (size_t workerIndex = 0; workerIndex < workerCount; ++workerIndex)
    {
        workers.emplace_back([&]()
        {
            while (!cancelRequested_)
            {
                size_t index = nextIndex.fetch_add(1);
                if (index >= hostCount)
                {
                    break;
                }

                uint32_t ipAddressNbo = range.hostAddressesNbo[index];
                NativeDiscoveredAsset asset{};
                ScanHost(ipAddressNbo, asset);

                // The callback is synchronous: the stack struct stays valid until the delegate
                // returns, and C# immediately copies it with Marshal.PtrToStructure. Every scanned
                // host is reported so the operator sees the full authorized range and can tell
                // Online, No Response, Filtered, and TimedOut apart. One slow host never blocks the
                // whole scan because each worker advances independently through the index queue.
                if (assetCallback_ != nullptr)
                {
                    std::lock_guard<std::mutex> lock(callbackMutex);
                    assetCallback_(&asset);
                    reported.fetch_add(1);
                }

                size_t done = completed.fetch_add(1) + 1;
                int percent = static_cast<int>((done * 100) / hostCount);
                ReportProgress(percent, "Scanned " + IpRangeHelper::ToString(ipAddressNbo));
            }
        });
    }

    for (std::thread& worker : workers)
    {
        if (worker.joinable())
        {
            worker.join();
        }
    }

    if (cancelRequested_)
    {
        NativeLogger::Warning("Native scan cancelled.");
        return 1;
    }

    std::ostringstream completeMessage;
    completeMessage << "Native scan completed. HostsScanned=" << completed.load()
                    << ", AssetsReported=" << reported.load();
    NativeLogger::Info(completeMessage.str());
    ReportProgress(100, "Native scan completed.");
    return 0;
}

void ScannerEngine::ScanHost(uint32_t ipAddressNbo, NativeDiscoveredAsset& asset)
{
    asset.ipAddressNbo = ipAddressNbo;
    asset.arpStatus = HOST_STATUS_UNKNOWN;
    asset.icmpStatus = HOST_STATUS_UNKNOWN;

    // Baseline identity defaults. These are never blanked by later probes; only upgraded.
    SetText(asset.vendor, sizeof(asset.vendor), "Unknown Vendor");
    SetText(asset.manufacturer, sizeof(asset.manufacturer), "Unknown Manufacturer");
    SetText(asset.deviceType, sizeof(asset.deviceType), "Unknown");

    // Step a: ARP discovery (local Layer-2 segment only). Provides the MAC and OUI manufacturer.
    if (options_.includeArp == 1 && !cancelRequested_)
    {
        ArpResult arp = ArpHelper::Probe(ipAddressNbo);
        if (arp.succeeded)
        {
            asset.isAlive = 1;
            asset.arpStatus = HOST_STATUS_ALIVE;
            asset.macLength = arp.macLength;
            std::memcpy(asset.macAddress, arp.macAddress, sizeof(asset.macAddress));
            SetText(asset.macText, sizeof(asset.macText), arp.macText);
            PopulateManufacturerBaseline(asset);
        }
        else
        {
            asset.arpStatus = HOST_STATUS_NO_RESPONSE;
        }
    }

    // Step b: ICMP discovery. ICMP is frequently blocked by Windows Firewall, so a no-response here
    // never excludes the host; ARP/TCP/UDP discovery still decides aliveness.
    if (options_.includeIcmp == 1 && !cancelRequested_)
    {
        IcmpProbeResult icmp = IcmpHelper::Probe(ipAddressNbo, std::max(100, options_.icmpTimeoutMs));
        if (icmp.succeeded)
        {
            asset.isAlive = 1;
            asset.icmpStatus = HOST_STATUS_ALIVE;
        }
        else
        {
            asset.icmpStatus = HOST_STATUS_NO_RESPONSE;
        }
    }

    // Step c: bounded TCP port scan over the requested authorized ports.
    if (options_.includeTcp == 1 && !cancelRequested_)
    {
        PopulateTcpResults(ipAddressNbo, asset);
    }

    // Step d: Deep Probe enrichment. The UDP discovery probes (SNMP/SSDP/WS-Discovery/mDNS) can also
    // reveal hosts that answered neither ARP, ICMP, nor any TCP port, so they run even when the host
    // has not yet been marked alive.
    if (options_.useDeepProbe == 1 && !cancelRequested_)
    {
        DeepProbeEngine::ResolveDeviceIdentity(asset, options_);
    }
    else if (asset.isAlive == 1 && options_.useReverseDns == 1 && !cancelRequested_)
    {
        // Minimal fallback when Deep Probe is disabled: still attempt a reverse DNS name.
        char hostBuffer[256]{};
        if (NameResolver::TryReverseDnsName(
                ipAddressNbo, hostBuffer, sizeof(hostBuffer),
                asset.discoveryNotes, static_cast<int>(sizeof(asset.discoveryNotes))))
        {
            SetText(asset.hostName, sizeof(asset.hostName), hostBuffer);
            SetText(asset.resolvedName, sizeof(asset.resolvedName), hostBuffer);
            SetText(asset.nameSource, sizeof(asset.nameSource), "Reverse DNS");
        }
    }

    if (asset.isAlive == 1 && !cancelRequested_)
    {
        SetText(asset.lastResponseUtc, sizeof(asset.lastResponseUtc), GetUtcNowText());
    }

    DeepProbeEngine::ClassifyDeviceType(asset);
    ApplyStatusTexts(asset, options_);
    SetText(asset.notes, sizeof(asset.notes), BuildNotes(asset));

    if (asset.isAlive == 1)
    {
        LogIdentitySummary(asset);
    }
}

void ScannerEngine::PopulateTcpResults(uint32_t ipAddressNbo, NativeDiscoveredAsset& asset)
{
    std::vector<int> ports = BuildPorts(options_);
    int storedCount = 0;

    for (int port : ports)
    {
        if (cancelRequested_ || storedCount >= 16)
        {
            break;
        }

        NativePortResult portResult = TcpScanner::ScanPort(
            ipAddressNbo,
            port,
            std::max(100, options_.tcpTimeoutMs),
            options_.includeBanners == 1);

        // A response (open or refused/closed) proves the host exists. Filtered/TimedOut do not.
        if (portResult.state == PORT_STATE_OPEN || portResult.state == PORT_STATE_CLOSED)
        {
            asset.isAlive = 1;
        }

        asset.ports[storedCount++] = portResult;
    }

    asset.portCount = storedCount;
}

void ScannerEngine::PopulateManufacturerBaseline(NativeDiscoveredAsset& asset)
{
    std::string vendor = ManufacturerResolver::LookupOui(asset.macText);
    if (!vendor.empty())
    {
        SetText(asset.vendor, sizeof(asset.vendor), vendor);
        SetText(asset.manufacturer, sizeof(asset.manufacturer), vendor);
        SetText(asset.manufacturerSource, sizeof(asset.manufacturerSource), "MAC OUI");
    }
}

void ScannerEngine::ApplyStatusTexts(NativeDiscoveredAsset& asset, const NativeScanOptions& options)
{
    SetText(asset.onlineStatus, sizeof(asset.onlineStatus), asset.isAlive == 1 ? "Online" : "No Response");
    SetText(asset.arpStatusText, sizeof(asset.arpStatusText), HostStatusToText(asset.arpStatus));

    if (options.includeIcmp == 1)
    {
        SetText(asset.icmpStatusText, sizeof(asset.icmpStatusText), HostStatusToText(asset.icmpStatus));
    }
    else
    {
        SetText(asset.icmpStatusText, sizeof(asset.icmpStatusText), "Not Checked");
    }
}

std::string ScannerEngine::HostStatusToText(int status)
{
    switch (status)
    {
    case HOST_STATUS_ALIVE:
        return "Online";
    case HOST_STATUS_NO_RESPONSE:
        return "No Response";
    case HOST_STATUS_ERROR:
        return "Error";
    default:
        return "Unknown";
    }
}

void ScannerEngine::LogIdentitySummary(const NativeDiscoveredAsset& asset)
{
    // Concise one-host identity summary. Individual failed sub-probes are not logged here to avoid
    // log spam; a verbose mode can be added later if deeper diagnostics are required.
    std::ostringstream summary;
    summary << "Identity for " << IpRangeHelper::ToString(asset.ipAddressNbo)
            << ": Online=" << (asset.isAlive == 1 ? "True" : "False")
            << ", MAC=" << (asset.macText[0] != '\0' ? asset.macText : "n/a")
            << ", Manufacturer=" << asset.manufacturer
            << ", ManufacturerSource=" << (asset.manufacturerSource[0] != '\0' ? asset.manufacturerSource : "n/a")
            << ", ResolvedName=" << (asset.resolvedName[0] != '\0' ? asset.resolvedName : "n/a")
            << ", NameSource=" << (asset.nameSource[0] != '\0' ? asset.nameSource : "n/a")
            << ", DeviceType=" << asset.deviceType;
    NativeLogger::Info(summary.str());
}

void ScannerEngine::ReportProgress(int percentComplete, const std::string& message) const
{
    if (progressCallback_ != nullptr)
    {
        progressCallback_(std::max(0, std::min(100, percentComplete)), message.c_str());
    }
}

std::vector<int> ScannerEngine::BuildPorts(const NativeScanOptions& options)
{
    std::vector<int> ports;
    int count = std::max(0, std::min(options.portCount, 32));
    for (int index = 0; index < count; ++index)
    {
        int port = options.ports[index];
        if (port > 0 && port <= 65535 && std::find(ports.begin(), ports.end(), port) == ports.end())
        {
            ports.push_back(port);
        }
    }

    if (ports.empty())
    {
        ports = { 22, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389 };
    }

    return ports;
}

std::string ScannerEngine::BuildNotes(const NativeDiscoveredAsset& asset)
{
    std::ostringstream notes;

    if (asset.arpStatus == HOST_STATUS_NO_RESPONSE)
    {
        notes << "ARP no response; MAC address is only available on the local broadcast segment. ";
    }

    if (asset.icmpStatus == HOST_STATUS_NO_RESPONSE)
    {
        notes << "ICMP no response; Windows Firewall or network policy may block echo. ";
    }

    for (int index = 0; index < asset.portCount; ++index)
    {
        const NativePortResult& port = asset.ports[index];
        if (port.banner[0] != '\0')
        {
            notes << port.serviceName << " banner: " << port.banner << " ";
        }
    }

    if (asset.isAlive == 0)
    {
        notes << "No ARP, ICMP, TCP, SNMP, SSDP, mDNS, or WS-Discovery response observed.";
    }

    return notes.str();
}

void ScannerEngine::SetText(char* destination, size_t destinationSize, const std::string& value)
{
    if (destination == nullptr || destinationSize == 0)
    {
        return;
    }

    std::string trimmed = value.substr(0, destinationSize - 1);
    std::memset(destination, 0, destinationSize);
    std::memcpy(destination, trimmed.c_str(), trimmed.size());
}

std::string ScannerEngine::GetUtcNowText()
{
    auto now = std::chrono::system_clock::now();
    std::time_t nowTime = std::chrono::system_clock::to_time_t(now);
    std::tm utcTime{};
    gmtime_s(&utcTime, &nowTime);

    char buffer[32]{};
    std::strftime(buffer, sizeof(buffer), "%Y-%m-%dT%H:%M:%SZ", &utcTime);
    return buffer;
}
