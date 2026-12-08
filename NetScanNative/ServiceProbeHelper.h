#pragma once

#include <cstdint>
#include <string>

// Result of an unauthenticated HTTP inspection. Only a single GET / request is sent. No credentials,
// no login form submission, and no path brute forcing are performed.
struct HttpInspectionResult
{
    bool responded = false;
    bool looksLikeHttp = false;
    std::string statusLine;
    std::string serverHeader;     // Server:
    std::string wwwAuthenticate;  // WWW-Authenticate: (often reveals device realm/brand)
    std::string location;         // Location: (redirect target)
    std::string title;            // <title> text
    std::string hostHeaderUsed;   // Host: value that was sent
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
    // Sends "GET / HTTP/1.1" using hostHeader when provided, otherwise the IP address.
    // Works on any TCP port. looksLikeHttp is set only when the reply starts with HTTP/.
    static HttpInspectionResult InspectHttp(
        uint32_t ipAddressNbo,
        int port,
        int timeoutMs,
        const char* hostHeader = nullptr);

    // Reads the server certificate CN/SAN without validating trust (discovery only, no credentials).
    static TlsCertificateResult InspectTlsCertificate(uint32_t ipAddressNbo, int port, int timeoutMs);

    // True when the first line of a TCP reply is an HTTP status line.
    static bool LooksLikeHttp(const std::string& text);
};
