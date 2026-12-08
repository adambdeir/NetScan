#pragma once

#include <cstdint>
#include <string>
#include <vector>

// Layered, unauthenticated host-name discovery used by the Deep Probe engine.
// Every method is best-effort: a "no response" result is NEVER treated as proof a device is absent.
//
// IP byte-order contract for this whole module:
//   * ipAddressNbo is ALWAYS network byte order (the same value used by Winsock sockaddr_in).
//   * sockaddr_in.sin_addr.s_addr receives ipAddressNbo directly. Do not call htonl/ntohl on it.
//   * Reverse byte handling once and only once; double-reversing produces wrong PTR lookups.
class NameResolver
{
public:
    // Reverse DNS / PTR using getnameinfo(). Returns true and fills outputName on success.
    static bool TryReverseDnsName(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // Reads this computer's hosts file for names assigned to the address. This is how a browser
    // finds names such as "ai-server" when they were never published as a PTR record.
    static bool TryHostsFileName(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // Forward DNS (A record + search suffixes + hosts file) confirming that name maps back to
    // this address. On success canonicalName is the FQDN Windows resolved, which may be longer
    // than the short name that was asked for.
    static bool ConfirmForwardDns(
        const std::string& name,
        uint32_t ipAddressNbo,
        std::string& canonicalName);

    // NetBIOS Node Status over UDP 137 (equivalent to nbtstat -A <ip>).
    static bool TryNetBiosNodeStatus(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // LLMNR (UDP 5355) reverse lookup is not in the spec. Kept for wiring completeness.
    static bool TryLlmnRDiscovery(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // Unicast LLMNR A-query for a candidate short name. Confirms a NetBIOS/hosts name on the
    // local link when DNS has no PTR.
    static bool TryLlmnRForwardName(
        uint32_t ipAddressNbo,
        const std::string& candidateName,
        std::string& confirmedName,
        char* notes,
        int notesLength);

    // mDNS / Bonjour over UDP 5353. Performs a reverse PTR query to recover a ".local" host name.
    static bool TryMdnsDiscovery(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // Pulls a host name out of an HTTP Location / redirect URL. Rejects raw IP addresses.
    static std::string ExtractHostFromUrl(const std::string& url);

    // True when the string looks like a host or FQDN rather than a page title or sentence.
    static bool IsLikelyHostName(const std::string& name);

    // Strips a trailing DNS dot and surrounding whitespace.
    static std::string NormalizeHostName(const std::string& name);
};
