#pragma once

#include "NetScanNative.h"

#include <WinSock2.h>
#include <cstdint>
#include <string>

class TcpScanner
{
public:
    static NativePortResult ScanPort(uint32_t ipAddressNbo, int port, int timeoutMs, bool includeBanner);
    static std::string GetServiceName(int port);

private:
    static int ConnectSocket(uint32_t ipAddressNbo, int port, int timeoutMs, SOCKET& connectedSocket);
};
