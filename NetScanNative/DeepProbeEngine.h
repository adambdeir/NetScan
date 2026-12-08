#pragma once

#include "NetScanNative.h"

// Orchestrates the layered, unauthenticated Deep Probe identity enrichment for a single asset.
//
// Security scope (enforced by design): discovery only. No exploits, no stealth/evasion, no firewall
// bypass, no vulnerability checks, no password/brute-force attempts, no credentialed access, and no
// full 65,535-port sweeps. Blocked/no-response ports stay classified as Filtered/TimedOut/No Response.
//
// Name priority (strongest wins; weaker methods only append to discoveryNotes):
//   SNMP sysName > Reverse DNS / Hosts / Forward DNS > NetBIOS > mDNS > LLMNR >
//   HTTP Location/Host > WS-Discovery > SSDP > TLS certificate > HTTP Title
//
// Manufacturer priority:
//   SNMP > SSDP > WS-Discovery > HTTP > mDNS > TLS > MAC OUI > Unknown Manufacturer
class DeepProbeEngine
{
public:
    // Runs the enabled probes concurrently and fills resolvedName/nameSource/manufacturer/
    // manufacturerSource/model/firmwareOrOs/discoveryNotes. Independent probes share one timeout
    // window instead of running one after another. Rank still decides which name wins, so a slower
    // stronger source (SNMP) replaces a faster weaker one (HTTP title). May also set isAlive if
    // SNMP/SSDP/mDNS/WS-Discovery answer.
    static void ResolveDeviceIdentity(NativeDiscoveredAsset& asset, const NativeScanOptions& options);

    // Applies device-type heuristics from open ports, banners, and discovered identity text.
    static void ClassifyDeviceType(NativeDiscoveredAsset& asset);
};
