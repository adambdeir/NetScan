#pragma once

#include <string>
#include "NetScanNative.h"

class NativeLogger
{
public:
    static void SetCallback(NativeLogCallback callback);
    static void Info(const std::string& message);
    static void Warning(const std::string& message);
    static void Error(const std::string& message);

private:
    static void Write(const std::string& level, const std::string& message);
    static void WriteLocalFile(const std::string& line);
};
