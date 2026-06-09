#pragma once

#include <cstdint>
#include <string>

// Result of an unauthenticated HTTP inspection. Only a single GET / request is sent. No credentials,
// no login form submission, and no path brute forcing are performed.
struct HttpInspectionResult
{
    bool responded = false;
    std::string statusLine;
    std::string serverHeader;     // Server:
    std::string wwwAuthenticate;  // WWW-Authenticate: (often reveals device realm/brand)
    std::string location;         // Location: (redirect target)
    std::string title;            // <title> text
};

// Result of a first-pass TLS certificate inspection (subject CN / SAN only).
struct TlsCertificateResult
{
    bool responded = false;
    std::string commonName;
    std::string subjectAltName;
};

class ServiceProbeHelper
{
public:
    // Sends "GET / HTTP/1.1" and parses the status line, key headers, and the HTML <title>.
    static HttpInspectionResult InspectHttp(uint32_t ipAddressNbo, int port, int timeoutMs);

    // Reads the server certificate CN/SAN without validating trust (discovery only, no credentials).
    static TlsCertificateResult InspectTlsCertificate(uint32_t ipAddressNbo, int port, int timeoutMs);
};
