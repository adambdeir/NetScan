#pragma once

#include <cstdint>
#include <string>

// Result of an unauthenticated SNMPv2c "system" group probe.
// Only standard read-only OIDs are queried. No write operations, no SNMPv3 credentials, and no
// community brute forcing are performed. A missing community simply yields responded == false.
struct SnmpProbeResult
{
    bool responded = false;
    std::string sysDescr;     // 1.3.6.1.2.1.1.1.0
    std::string sysObjectId;  // 1.3.6.1.2.1.1.2.0 (dotted OID text)
    std::string sysName;      // 1.3.6.1.2.1.1.5.0
    std::string sysLocation;  // 1.3.6.1.2.1.1.6.0
    std::string sysContact;   // 1.3.6.1.2.1.1.4.0
};

class SnmpHelper
{
public:
    // Probes the SNMP "system" group using a single GET per OID over UDP 161.
    // sysDescr is queried first; if the device does not answer, the remaining OIDs are skipped so
    // non-SNMP hosts only cost one timeout.
    static SnmpProbeResult ProbeSystemInfo(uint32_t ipAddressNbo, const std::string& community, int timeoutMs);

    // Backwards-compatible helper retained for callers that only need sysDescr.
    static SnmpProbeResult ProbeSysDescr(uint32_t ipAddressNbo, const std::string& community, int timeoutMs);

private:
    static std::string ExtractPrintableText(const unsigned char* data, int length);
};
