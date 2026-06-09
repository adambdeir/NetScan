#include "NetScanNative.h"

#include "NativeLogger.h"
#include "ScannerEngine.h"

#include <WinSock2.h>
#include <atomic>
#include <cstring>
#include <sstream>

namespace
{
    std::atomic<bool> g_cancelRequested{ false };

    bool ValidateOptions(const NativeScanOptions* options, std::string& errorMessage)
    {
        if (options == nullptr)
        {
            errorMessage = "NativeScanOptions pointer was null.";
            return false;
        }

        if (options->subnetCidr[0] == '\0')
        {
            errorMessage = "Subnet CIDR was empty.";
            return false;
        }

        if (strnlen_s(options->subnetCidr, sizeof(options->subnetCidr)) >= sizeof(options->subnetCidr))
        {
            errorMessage = "Subnet CIDR was not null-terminated.";
            return false;
        }

        if (options->portCount < 0 || options->portCount > 32)
        {
            errorMessage = "Port count must be between 0 and 32.";
            return false;
        }

        return true;
    }
}

int __stdcall StartNetworkScan(
    const NativeScanOptions* options,
    NativeProgressCallback progressCallback,
    NativeAssetCallback assetCallback,
    NativeLogCallback logCallback)
{
    NativeLogger::SetCallback(logCallback);
    bool wsaStarted = false;

    try
    {
        std::string validationError;
        if (!ValidateOptions(options, validationError))
        {
            NativeLogger::Error(validationError);
            return -1;
        }

        g_cancelRequested = false;

        WSADATA wsaData{};
        int startupResult = WSAStartup(MAKEWORD(2, 2), &wsaData);
        if (startupResult != 0)
        {
            std::ostringstream message;
            message << "WSAStartup failed. Error=" << startupResult;
            NativeLogger::Error(message.str());
            return -2;
        }

        wsaStarted = true;
        NativeLogger::Info("WSAStartup completed. Starting native scan.");
        ScannerEngine engine(*options, progressCallback, assetCallback, g_cancelRequested);
        int result = engine.Run();

        WSACleanup();
        wsaStarted = false;
        NativeLogger::Info("WSACleanup completed.");
        return result;
    }
    catch (const std::exception& ex)
    {
        NativeLogger::Error(std::string("Unhandled native scan exception: ") + ex.what());
        if (wsaStarted)
        {
            WSACleanup();
        }

        return -100;
    }
    catch (...)
    {
        NativeLogger::Error("Unhandled unknown native scan exception.");
        if (wsaStarted)
        {
            WSACleanup();
        }

        return -101;
    }
}

void __stdcall RequestCancelScan()
{
    g_cancelRequested = true;
    NativeLogger::Warning("Native cancellation flag set.");
}

void __stdcall ResetCancelScan()
{
    g_cancelRequested = false;
    NativeLogger::Info("Native cancellation flag reset.");
}

const char* __stdcall GetScannerVersion()
{
    return "NetScanNative 2.0.0";
}
