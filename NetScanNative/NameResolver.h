#pragma once

#include <cstdint>
#include <string>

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

    // NetBIOS Node Status over UDP 137 (equivalent to nbtstat -A <ip>).
    static bool TryNetBiosNodeStatus(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // LLMNR over UDP 5355. Reverse name resolution is not part of the LLMNR spec, so this is a
    // documented stub kept for build/wiring completeness. See the .cpp TODO for details.
    static bool TryLlmnRDiscovery(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);

    // mDNS / Bonjour over UDP 5353. Performs a reverse PTR query to recover a ".local" host name.
    static bool TryMdnsDiscovery(
        uint32_t ipAddressNbo,
        char* outputName,
        int outputNameLength,
        char* notes,
        int notesLength);
};
