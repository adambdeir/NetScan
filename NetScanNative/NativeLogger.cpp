#include "NativeLogger.h"

#include <chrono>
#include <ctime>
#include <fstream>
#include <iomanip>
#include <mutex>
#include <sstream>
#include <Windows.h>

namespace
{
    std::mutex g_logMutex;
    NativeLogCallback g_logCallback = nullptr;

    std::string BuildTimestamp()
    {
        auto now = std::chrono::system_clock::now();
        std::time_t nowTime = std::chrono::system_clock::to_time_t(now);
        std::tm localTime{};
        localtime_s(&localTime, &nowTime);

        std::ostringstream stream;
        stream << std::put_time(&localTime, "%Y-%m-%d %H:%M:%S");
        return stream.str();
    }
}

void NativeLogger::SetCallback(NativeLogCallback callback)
{
    std::lock_guard<std::mutex> lock(g_logMutex);
    g_logCallback = callback;
}

void NativeLogger::Info(const std::string& message)
{
    Write("INFO", message);
}

void NativeLogger::Warning(const std::string& message)
{
    Write("WARN", message);
}

void NativeLogger::Error(const std::string& message)
{
    Write("ERROR", message);
}

void NativeLogger::Write(const std::string& level, const std::string& message)
{
    try
    {
        std::string line = BuildTimestamp() + " [" + level + "] " + message;

        NativeLogCallback callback = nullptr;
        {
            std::lock_guard<std::mutex> lock(g_logMutex);
            callback = g_logCallback;
        }

        if (callback != nullptr)
        {
            callback(line.c_str());
        }

        WriteLocalFile(line);
    }
    catch (...)
    {
        // Native diagnostics must never destabilize the scanner or host process.
    }
}

void NativeLogger::WriteLocalFile(const std::string& line)
{
    try
    {
        CreateDirectoryA("C:\\Temp", nullptr);
        CreateDirectoryA("C:\\Temp\\NetScan", nullptr);

        std::ofstream file("C:\\Temp\\NetScan\\NetScanNative.log", std::ios::app);
        if (file.is_open())
        {
            file << line << std::endl;
        }
    }
    catch (...)
    {
        // Local native file logging is best-effort; C# AppLogger remains the primary log path.
    }
}
