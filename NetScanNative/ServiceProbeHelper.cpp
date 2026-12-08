#include "ServiceProbeHelper.h"

#include "IpRangeHelper.h"
#include "NameResolver.h"
#include "ScanThrottle.h"

#define SECURITY_WIN32
#include <WinSock2.h>
#include <WS2tcpip.h>
#include <Windows.h>
#include <wincrypt.h>
#include <security.h>
#include <schannel.h>
#include <algorithm>
#include <cctype>
#include <cstring>
#include <sstream>
#include <vector>

namespace
{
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
        if (start == std::string::npos)
        {
            return "";
        }

        return value.substr(start, end - start + 1);
    }

    // Connects with a bounded timeout using a non-blocking socket, then switches back to blocking.
    SOCKET ConnectWithTimeout(uint32_t ipAddressNbo, int port, int timeoutMs)
    {
        if (!ScanThrottle::Instance().AcquireProbe(ipAddressNbo))
        {
            return INVALID_SOCKET;
        }

        SOCKET socketHandle = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
        if (socketHandle == INVALID_SOCKET)
        {
            return INVALID_SOCKET;
        }

        u_long nonBlocking = 1;
        ioctlsocket(socketHandle, FIONBIO, &nonBlocking);

        sockaddr_in address{};
        address.sin_family = AF_INET;
        address.sin_addr.s_addr = ipAddressNbo;
        address.sin_port = htons(static_cast<u_short>(port));

        int connectResult = connect(socketHandle, reinterpret_cast<sockaddr*>(&address), sizeof(address));
        if (connectResult == 0)
        {
            u_long blocking = 0;
            ioctlsocket(socketHandle, FIONBIO, &blocking);
            return socketHandle;
        }

        int error = WSAGetLastError();
        if (error != WSAEWOULDBLOCK && error != WSAEINPROGRESS && error != WSAEINVAL)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        fd_set writeSet;
        FD_ZERO(&writeSet);
        FD_SET(socketHandle, &writeSet);

        timeval timeout{};
        timeout.tv_sec = timeoutMs / 1000;
        timeout.tv_usec = (timeoutMs % 1000) * 1000;

        if (select(0, nullptr, &writeSet, nullptr, &timeout) <= 0)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        int socketError = 0;
        int socketErrorLength = sizeof(socketError);
        getsockopt(socketHandle, SOL_SOCKET, SO_ERROR, reinterpret_cast<char*>(&socketError), &socketErrorLength);
        if (socketError != 0)
        {
            closesocket(socketHandle);
            return INVALID_SOCKET;
        }

        u_long blocking = 0;
        ioctlsocket(socketHandle, FIONBIO, &blocking);
        return socketHandle;
    }

    std::string ReceiveResponse(SOCKET socketHandle, int timeoutMs)
    {
        DWORD receiveTimeout = static_cast<DWORD>(timeoutMs);
        setsockopt(socketHandle, SOL_SOCKET, SO_RCVTIMEO,
            reinterpret_cast<const char*>(&receiveTimeout), sizeof(receiveTimeout));

        std::string response;
        char buffer[2048];
        int totalReceived = 0;

        // Read a few chunks so the <title> in the body is captured, but stay bounded for speed.
        for (int reads = 0; reads < 4; ++reads)
        {
            int received = recv(socketHandle, buffer, static_cast<int>(sizeof(buffer)), 0);
            if (received <= 0)
            {
                break;
            }

            response.append(buffer, received);
            totalReceived += received;
            if (totalReceived > 16384)
            {
                break;
            }
        }

        return response;
    }

    std::string ExtractHeader(const std::string& response, const std::string& headerNameLower)
    {
        std::istringstream reader(response);
        std::string line;
        while (std::getline(reader, line))
        {
            std::string lowered = ToLower(line);
            if (lowered.rfind(headerNameLower, 0) == 0)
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

    std::string ExtractTitle(const std::string& response)
    {
        std::string lowered = ToLower(response);
        size_t openTag = lowered.find("<title");
        if (openTag == std::string::npos)
        {
            return "";
        }

        size_t openEnd = lowered.find('>', openTag);
        if (openEnd == std::string::npos)
        {
            return "";
        }

        size_t closeTag = lowered.find("</title>", openEnd);
        if (closeTag == std::string::npos)
        {
            return "";
        }

        std::string title = response.substr(openEnd + 1, closeTag - openEnd - 1);
        title = Trim(title);
        if (title.size() > 200)
        {
            title.resize(200);
        }

        return title;
    }
}

bool ServiceProbeHelper::LooksLikeHttp(const std::string& text)
{
    std::string trimmed = Trim(text);
    if (trimmed.size() < 5)
    {
        return false;
    }

    std::string lowered = ToLower(trimmed.substr(0, 8));
    return lowered.rfind("http/", 0) == 0;
}

HttpInspectionResult ServiceProbeHelper::InspectHttp(
    uint32_t ipAddressNbo,
    int port,
    int timeoutMs,
    const char* hostHeader)
{
    HttpInspectionResult result;

    SOCKET socketHandle = ConnectWithTimeout(ipAddressNbo, port, timeoutMs);
    if (socketHandle == INVALID_SOCKET)
    {
        return result;
    }

    try
    {
        std::string ipText = IpRangeHelper::ToString(ipAddressNbo);
        std::string host = (hostHeader != nullptr && hostHeader[0] != '\0')
            ? std::string(hostHeader)
            : ipText;
        result.hostHeaderUsed = host;

        std::string request =
            "GET / HTTP/1.1\r\n"
            "Host: " + host + "\r\n"
            "User-Agent: NetScan/1.0\r\n"
            "Accept: */*\r\n"
            "Connection: close\r\n\r\n";

        if (send(socketHandle, request.c_str(), static_cast<int>(request.size()), 0) != SOCKET_ERROR)
        {
            std::string response = ReceiveResponse(socketHandle, timeoutMs);
            if (!response.empty())
            {
                result.responded = true;

                std::istringstream reader(response);
                std::getline(reader, result.statusLine);
                result.statusLine = Trim(result.statusLine);
                result.looksLikeHttp = LooksLikeHttp(result.statusLine);

                result.serverHeader = ExtractHeader(response, "server:");
                result.wwwAuthenticate = ExtractHeader(response, "www-authenticate:");
                result.location = ExtractHeader(response, "location:");
                result.title = ExtractTitle(response);
            }
        }
    }
    catch (...)
    {
        // HTTP inspection is optional enrichment.
    }

    closesocket(socketHandle);
    return result;
}

TlsCertificateResult ServiceProbeHelper::InspectTlsCertificate(
    uint32_t ipAddressNbo,
    int port,
    int timeoutMs)
{
    TlsCertificateResult result;
    SOCKET socketHandle = ConnectWithTimeout(ipAddressNbo, port, timeoutMs);
    if (socketHandle == INVALID_SOCKET)
    {
        return result;
    }

    CredHandle credentials{};
    CtxtHandle context{};
    bool haveCredentials = false;
    bool haveContext = false;
    PCCERT_CONTEXT certificate = nullptr;

    try
    {
        SCHANNEL_CRED credentialData{};
        credentialData.dwVersion = SCHANNEL_CRED_VERSION;
        credentialData.dwFlags = SCH_CRED_MANUAL_CRED_VALIDATION | SCH_CRED_NO_DEFAULT_CREDS |
            SCH_CRED_NO_SERVERNAME_CHECK;

        TimeStamp expiry{};
        SECURITY_STATUS status = AcquireCredentialsHandleA(
            nullptr,
            const_cast<SEC_CHAR*>("Microsoft Unified Security Protocol Provider"),
            SECPKG_CRED_OUTBOUND,
            nullptr,
            &credentialData,
            nullptr,
            nullptr,
            &credentials,
            &expiry);
        if (status != SEC_E_OK)
        {
            closesocket(socketHandle);
            return result;
        }

        haveCredentials = true;

        DWORD contextFlags = ISC_REQ_ALLOCATE_MEMORY | ISC_REQ_CONFIDENTIALITY | ISC_REQ_REPLAY_DETECT |
            ISC_REQ_SEQUENCE_DETECT | ISC_REQ_STREAM | ISC_REQ_MANUAL_CRED_VALIDATION |
            ISC_REQ_USE_SUPPLIED_CREDS;

        std::string targetName = IpRangeHelper::ToString(ipAddressNbo);
        std::vector<unsigned char> incoming;
        SecBufferDesc* inputDescriptor = nullptr;
        SecBuffer inputBuffers[2]{};
        SecBufferDesc inputDesc{};

        DWORD timeout = static_cast<DWORD>(std::max(100, timeoutMs));
        setsockopt(socketHandle, SOL_SOCKET, SO_RCVTIMEO, reinterpret_cast<const char*>(&timeout), sizeof(timeout));
        setsockopt(socketHandle, SOL_SOCKET, SO_SNDTIMEO, reinterpret_cast<const char*>(&timeout), sizeof(timeout));

        for (int round = 0; round < 8; ++round)
        {
            SecBuffer outputBuffer{};
            outputBuffer.BufferType = SECBUFFER_TOKEN;
            SecBufferDesc outputDesc{};
            outputDesc.ulVersion = SECBUFFER_VERSION;
            outputDesc.cBuffers = 1;
            outputDesc.pBuffers = &outputBuffer;

            DWORD outFlags = 0;
            status = InitializeSecurityContextA(
                &credentials,
                haveContext ? &context : nullptr,
                const_cast<SEC_CHAR*>(targetName.c_str()),
                contextFlags,
                0,
                SECURITY_NATIVE_DREP,
                inputDescriptor,
                0,
                haveContext ? nullptr : &context,
                &outputDesc,
                &outFlags,
                &expiry);

            if (!haveContext && (status == SEC_E_OK || status == SEC_I_CONTINUE_NEEDED))
            {
                haveContext = true;
            }

            if (outputBuffer.cbBuffer > 0 && outputBuffer.pvBuffer != nullptr)
            {
                send(socketHandle, static_cast<const char*>(outputBuffer.pvBuffer),
                    static_cast<int>(outputBuffer.cbBuffer), 0);
                FreeContextBuffer(outputBuffer.pvBuffer);
            }

            if (status == SEC_E_OK)
            {
                break;
            }

            if (status != SEC_I_CONTINUE_NEEDED)
            {
                break;
            }

            char chunk[8192];
            int received = recv(socketHandle, chunk, static_cast<int>(sizeof(chunk)), 0);
            if (received <= 0)
            {
                break;
            }

            incoming.assign(reinterpret_cast<unsigned char*>(chunk), reinterpret_cast<unsigned char*>(chunk) + received);
            inputBuffers[0].BufferType = SECBUFFER_TOKEN;
            inputBuffers[0].cbBuffer = static_cast<unsigned long>(incoming.size());
            inputBuffers[0].pvBuffer = incoming.data();
            inputBuffers[1].BufferType = SECBUFFER_EMPTY;
            inputBuffers[1].cbBuffer = 0;
            inputBuffers[1].pvBuffer = nullptr;
            inputDesc.ulVersion = SECBUFFER_VERSION;
            inputDesc.cBuffers = 2;
            inputDesc.pBuffers = inputBuffers;
            inputDescriptor = &inputDesc;
        }

        if (haveContext)
        {
            status = QueryContextAttributesA(&context, SECPKG_ATTR_REMOTE_CERT_CONTEXT, &certificate);
            if (status == SEC_E_OK && certificate != nullptr)
            {
                char commonName[256]{};
                if (CertGetNameStringA(
                        certificate,
                        CERT_NAME_SIMPLE_DISPLAY_TYPE,
                        0,
                        nullptr,
                        commonName,
                        static_cast<DWORD>(sizeof(commonName))) > 1)
                {
                    result.commonName = NameResolver::NormalizeHostName(commonName);
                }

                char subjectAlt[512]{};
                if (CertGetNameStringA(
                        certificate,
                        CERT_NAME_DNS_TYPE,
                        0,
                        nullptr,
                        subjectAlt,
                        static_cast<DWORD>(sizeof(subjectAlt))) > 1)
                {
                    result.subjectAltName = NameResolver::NormalizeHostName(subjectAlt);
                }

                result.responded = !result.commonName.empty() || !result.subjectAltName.empty();
                CertFreeCertificateContext(certificate);
                certificate = nullptr;
            }
        }
    }
    catch (...)
    {
        // TLS inspection is optional enrichment. Failure leaves the port as open HTTPS.
    }

    if (certificate != nullptr)
    {
        CertFreeCertificateContext(certificate);
    }

    if (haveContext)
    {
        DeleteSecurityContext(&context);
    }

    if (haveCredentials)
    {
        FreeCredentialsHandle(&credentials);
    }

    closesocket(socketHandle);
    return result;
}
