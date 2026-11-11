#include "ScannerEngine.h"

#include "ArpHelper.h"
#include "DeepProbeEngine.h"
#include "IcmpHelper.h"
#include "IpRangeHelper.h"
#include "ManufacturerResolver.h"
#include "NameResolver.h"
#include "NativeLogger.h"
#include "ScanThrottle.h"
#include "ServiceFingerprinter.h"
#include "SynScanner.h"
#include "TargetPlanner.h"
#include "TcpScanner.h"

#include <algorithm>
#include <chrono>
#include <cstring>
#include <iomanip>
#include <mutex>
#include <sstream>
#include <thread>

namespace
{
    std::string FormatDuration(int totalSeconds)
    {
        if (totalSeconds < 0)
        {
            return "n/a";
        }

        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;
        std::ostringstream stream;
        if (hours > 0)
        {
            stream << hours << ":" << std::setw(2) << std::setfill('0') << minutes
                   << ":" << std::setw(2) << std::setfill('0') << seconds;
            return stream.str();
        }

        stream << std::setw(2) << std::setfill('0') << minutes
               << ":" << std::setw(2) << std::setfill('0') << seconds;
        return stream.str();
    }

    // True when the MAC is FF-FF-FF-FF-FF-FF, the address ARP reports for a subnet broadcast address.
    bool IsBroadcastMac(const unsigned char* macAddress, int macLength)
    {
        if (macAddress == nullptr || macLength != 6)
        {
            return false;
        }

        for (int index = 0; index < macLength; ++index)
        {
            if (macAddress[index] != 0xFF)
            {
                return false;
            }
        }

        return true;
    }

    // Adds one fragment to the asset's discovery notes, separated by " | ", truncating to the buffer.
    void AppendDiscoveryNote(NativeDiscoveredAsset& asset, const std::string& fragment)
    {
        std::string current = asset.discoveryNotes;
        std::string combined = current.empty() ? fragment : current + " | " + fragment;
        size_t length = std::min(combined.size(), sizeof(asset.discoveryNotes) - 1);
        std::memcpy(asset.discoveryNotes, combined.data(), length);
        asset.discoveryNotes[length] = '\0';
    }

    struct HostSlot
    {
        bool held = false;

        HostSlot()
        {
            held = ScanThrottle::Instance().AcquireHostSlot();
        }

        ~HostSlot()
        {
            if (held)
            {
                ScanThrottle::Instance().ReleaseHostSlot();
            }
        }
    };
}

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
    // Intervals only. Host addresses are computed from an index so a large range does not allocate
    // one entry per IP. Visit order is a reversible permutation when randomization is on.
    TargetPlan plan = TargetPlanner::Build(options_);
    if (!plan.isValid)
    {
        NativeLogger::Error(plan.errorMessage);
        return -3;
    }

    int inFlight = options_.maxInFlightHosts <= 0 ? 64 : std::max(1, std::min(options_.maxInFlightHosts, 256));
    ScanThrottle::Instance().Configure(
        options_.maxGlobalProbesPerSecond,
        options_.maxPer24ProbesPerSecond,
        inFlight,
        &cancelRequested_);

    struct ThrottleReset
    {
        ~ThrottleReset()
        {
            SynScanner::Shutdown();
            ScanThrottle::Instance().Reset();
        }
    } throttleReset;

    std::ostringstream startMessage;
    startMessage << "Native scan planned. Hosts=" << plan.hostCount
                 << ", ThisShard=" << plan.shardHostCount
                 << ", Shard=" << (plan.shardIndex + 1) << "/" << plan.shardCount
                 << ", Randomize=" << (plan.randomize ? "On" : "Off")
                 << ", Seed=" << plan.seedUsed
                 << ", DeepProbe=" << (options_.useDeepProbe == 1 ? "On" : "Off")
                 << ", Syn=" << (options_.useSynScan == 1 ? "On" : "Off");
    NativeLogger::Info(startMessage.str());
    ReportProgress(0, "Native scanner initialized.");

    std::atomic<uint64_t> nextStep{ 0 };
    std::atomic<uint64_t> completed{ 0 };
    std::atomic<uint64_t> reported{ 0 };
    std::atomic<long long> lastReportMs{ 0 };
    const uint64_t stepCount = plan.hostCount;
    const uint64_t plannedHosts = plan.shardHostCount;
    const auto started = std::chrono::steady_clock::now();

    auto reportThroughput = [&](bool force)
    {
        long long nowMs = std::chrono::duration_cast<std::chrono::milliseconds>(
            std::chrono::steady_clock::now().time_since_epoch()).count();
        long long previous = lastReportMs.load();
        if (!force && nowMs - previous < 250)
        {
            return;
        }

        lastReportMs.store(nowMs);
        uint64_t done = completed.load();
        double elapsedSeconds = std::chrono::duration<double>(std::chrono::steady_clock::now() - started).count();
        if (elapsedSeconds < 0.001)
        {
            elapsedSeconds = 0.001;
        }

        double hostsPerSecond = static_cast<double>(done) / elapsedSeconds;
        double probesPerSecond = static_cast<double>(ScanThrottle::Instance().ProbeCount()) / elapsedSeconds;
        int percent = plannedHosts == 0 ? 100 : static_cast<int>((done * 100) / plannedHosts);
        int etaSeconds = hostsPerSecond > 0.1
            ? static_cast<int>((static_cast<double>(plannedHosts - std::min(done, plannedHosts))) / hostsPerSecond)
            : -1;

        std::ostringstream message;
        message << "Progress " << percent << "%"
                << " | hosts " << done << "/" << plannedHosts
                << " | " << std::fixed << std::setprecision(1) << hostsPerSecond << " hosts/s"
                << " | " << std::setprecision(0) << probesPerSecond << " probes/s"
                << " | cap " << ScanThrottle::Instance().CurrentGlobalRate() << "/s"
                << " | ETA " << FormatDuration(etaSeconds)
                << " | shard " << (plan.shardIndex + 1) << "/" << plan.shardCount;
        ReportProgress(percent, message.str());
    };

    int requestedWorkers = options_.maxWorkerThreads <= 0 ? 16 : options_.maxWorkerThreads;
    size_t workerLimit = static_cast<size_t>(std::max(1, std::min(requestedWorkers, 256)));
    size_t workerCount = std::min(workerLimit, static_cast<size_t>(std::min<uint64_t>(plannedHosts, static_cast<uint64_t>(inFlight))));
    if (workerCount == 0)
    {
        workerCount = 1;
    }

    std::mutex callbackMutex;
    std::vector<std::thread> workers;
    for (size_t workerIndex = 0; workerIndex < workerCount; ++workerIndex)
    {
        workers.emplace_back([&]()
        {
            while (!cancelRequested_)
            {
                uint64_t step = nextStep.fetch_add(1);
                if (step >= stepCount)
                {
                    break;
                }

                uint64_t denseIndex = plan.VisitIndex(step);
                uint32_t ipAddressNbo = plan.IpAt(denseIndex);
                uint32_t hostOrder = ntohl(ipAddressNbo);
                if (!plan.InShard(hostOrder))
                {
                    continue;
                }

                HostSlot slot;
                if (!slot.held)
                {
                    break;
                }

                NativeDiscoveredAsset asset{};
                ScanHost(ipAddressNbo, asset);

                // The callback is synchronous. C# copies the struct before the callback returns.
                // Every in-shard host is reported so Online and No Response stay distinguishable.
                if (assetCallback_ != nullptr)
                {
                    std::lock_guard<std::mutex> lock(callbackMutex);
                    assetCallback_(&asset);
                    reported.fetch_add(1);
                }

                completed.fetch_add(1);
                reportThroughput(false);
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

    reportThroughput(true);

    if (cancelRequested_)
    {
        NativeLogger::Warning("Native scan cancelled.");
        return 1;
    }

    std::ostringstream completeMessage;
    completeMessage << "Native scan completed. HostsScanned=" << completed.load()
                    << ", AssetsReported=" << reported.load()
                    << ", Probes=" << ScanThrottle::Instance().ProbeCount();
    NativeLogger::Info(completeMessage.str());
    ReportProgress(100, "Native scan completed. " + completeMessage.str());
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

    // ARP, ICMP, and the TCP connect sweep all block on network timeouts. They do not depend on
    // each other, so they run together and the host waits for the slowest one. Probe threads write
    // local results only; this thread copies them onto the asset after the join so the fields are
    // not shared across threads.
    ArpResult arp{};
    IcmpProbeResult icmp{};
    std::thread arpThread;
    std::thread icmpThread;
    bool arpStarted = false;
    bool icmpStarted = false;

    if (options_.includeArp == 1 && !cancelRequested_)
    {
        arpStarted = true;
        arpThread = std::thread([ipAddressNbo, &arp]()
        {
            try
            {
                arp = ArpHelper::Probe(ipAddressNbo);
            }
            catch (const std::exception& ex)
            {
                NativeLogger::Error(std::string("ARP probe failed. ") + ex.what());
            }
            catch (...)
            {
                NativeLogger::Error("ARP probe failed with an unknown exception.");
            }
        });
    }

    if (options_.includeIcmp == 1 && !cancelRequested_)
    {
        icmpStarted = true;
        int icmpTimeoutMs = std::max(100, options_.icmpTimeoutMs);
        icmpThread = std::thread([ipAddressNbo, icmpTimeoutMs, &icmp]()
        {
            try
            {
                icmp = IcmpHelper::Probe(ipAddressNbo, icmpTimeoutMs);
            }
            catch (const std::exception& ex)
            {
                NativeLogger::Error(std::string("ICMP probe failed. ") + ex.what());
            }
            catch (...)
            {
                NativeLogger::Error("ICMP probe failed with an unknown exception.");
            }
        });
    }

    if (options_.includeTcp == 1 && !cancelRequested_)
    {
        PopulateTcpResults(ipAddressNbo, asset);
    }

    if (arpThread.joinable())
    {
        arpThread.join();
    }

    if (icmpThread.joinable())
    {
        icmpThread.join();
    }

    // ARP for a subnet's broadcast address "succeeds" with FF-FF-FF-FF-FF-FF. That is not a device,
    // so it is treated the same as no ARP reply.
    if (arpStarted && arp.succeeded && IsBroadcastMac(arp.macAddress, arp.macLength))
    {
        arp.succeeded = false;
        AppendDiscoveryNote(asset, "ARP returned the broadcast MAC FF-FF-FF-FF-FF-FF; this is a broadcast address, not a device");
    }

    if (arpStarted)
    {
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

    // ICMP is frequently blocked by Windows Firewall, so a no-response here never excludes the host.
    // ARP, TCP, and the UDP discovery probes still decide aliveness.
    if (icmpStarted)
    {
        if (icmp.succeeded)
        {
            asset.isAlive = 1;
            asset.icmpStatus = HOST_STATUS_ALIVE;
            asset.icmpRoundTripMs = static_cast<int>(icmp.roundTripTimeMs);
            asset.ttl = static_cast<int>(icmp.ttl);
        }
        else
        {
            asset.icmpStatus = HOST_STATUS_NO_RESPONSE;
        }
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
    ServiceFingerprinter::Apply(asset);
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
    // NativeDiscoveredAsset::ports holds 16 results. Extra requested ports are not probed.
    if (ports.size() > 16)
    {
        ports.resize(16);
    }

    const int timeoutMs = std::max(100, options_.tcpTimeoutMs);
    const int retries = std::max(0, options_.connectRetries);
    std::vector<NativePortResult> results;
    bool usedSyn = false;
    if (options_.useSynScan == 1)
    {
        SynScanOutcome synOutcome = SynScanner::ScanPorts(ipAddressNbo, ports, timeoutMs, retries, &cancelRequested_);
        if (synOutcome.available)
        {
            results = std::move(synOutcome.results);
            usedSyn = true;
        }
    }

    if (!usedSyn)
    {
        results = TcpScanner::ScanPorts(
            ipAddressNbo,
            ports,
            timeoutMs,
            options_.includeBanners == 1,
            &cancelRequested_,
            retries);
    }

    auto appendDiscovery = [&asset](const std::string& fragment)
    {
        if (fragment.empty())
        {
            return;
        }

        std::string current = asset.discoveryNotes;
        std::string combined = current.empty() ? fragment : current + " | " + fragment;
        SetText(asset.discoveryNotes, sizeof(asset.discoveryNotes), combined);
    };

    if (usedSyn)
    {
        appendDiscovery("TCP method: raw SYN");
    }
    else if (options_.useSynScan == 1)
    {
        appendDiscovery("TCP method: connect (raw SYN unavailable)");
    }

    int storedCount = 0;
    for (const NativePortResult& portResult : results)
    {
        if (storedCount >= 16)
        {
            break;
        }

        // A response (open or refused/closed) proves the host exists. Filtered/TimedOut do not.
        if (portResult.state == PORT_STATE_OPEN || portResult.state == PORT_STATE_CLOSED)
        {
            asset.isAlive = 1;
        }

        if (portResult.port == 22 && portResult.banner[0] != '\0')
        {
            SetText(asset.sshBanner, sizeof(asset.sshBanner), portResult.banner);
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
