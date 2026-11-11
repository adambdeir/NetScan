#include "ManufacturerResolver.h"

#include "NativeLogger.h"

#include <algorithm>
#include <atomic>
#include <cctype>
#include <fstream>
#include <mutex>
#include <unordered_map>

namespace
{
    // Logged only once so a missing OUI database does not spam the log on every host.
    std::atomic<bool> g_missingOuiLogged{ false };

    const std::unordered_map<std::string, std::string>& BuiltInOuiVendors()
    {
        static const std::unordered_map<std::string, std::string> table =
        {
            { "000569", "VMware" },
            { "000C29", "VMware" },
            { "001C14", "VMware" },
            { "005056", "VMware" },
            { "00005E", "IANA VRRP" },
            { "00155D", "Microsoft" },
            { "0050F2", "Microsoft" },
            { "001B21", "Intel" },
            { "3C970E", "Intel" },
            { "F0D5BF", "Intel" },
            { "001A4B", "Hewlett Packard" },
            { "00215A", "Hewlett Packard" },
            { "BCEAFA", "Hewlett Packard Enterprise" },
            { "001422", "Dell" },
            { "B083FE", "Dell" },
            { "D8BBC1", "Dell" },
            { "001B63", "Apple" },
            { "3C22FB", "Apple" },
            { "F0D1A9", "Apple" },
            { "001A2F", "Cisco" },
            { "001B54", "Cisco" },
            { "F44E05", "Cisco" },
            { "24A43C", "Ubiquiti" },
            { "788A20", "Ubiquiti" },
            { "DC9FDB", "Ubiquiti" },
            { "B827EB", "Raspberry Pi" },
            { "DCA632", "Raspberry Pi" },
            { "E45F01", "Raspberry Pi" }
        };

        return table;
    }

    // Normalizes a MAC string to the first 6 uppercase hex digits (the OUI), ignoring separators.
    std::string ExtractOui(const std::string& macText)
    {
        std::string oui;
        for (char value : macText)
        {
            if (value == '-' || value == ':' || value == ' ')
            {
                continue;
            }

            oui.push_back(static_cast<char>(std::toupper(static_cast<unsigned char>(value))));
            if (oui.size() == 6)
            {
                break;
            }
        }

        return oui;
    }

    // Loads C:\Temp\NetScan\oui.csv once. The bundled file has tens of thousands of rows, so
    // scanning it again for every host would dominate scan time.
    const std::unordered_map<std::string, std::string>& OuiDatabase()
    {
        static std::unordered_map<std::string, std::string> table;
        static std::once_flag loaded;

        std::call_once(loaded, []()
        {
            std::ifstream file("C:\\Temp\\NetScan\\oui.csv");
            if (!file.is_open())
            {
                if (!g_missingOuiLogged.exchange(true))
                {
                    NativeLogger::Info(
                        "OUI database not found. Manufacturer will use other discovery methods or Unknown Manufacturer.");
                }

                return;
            }

            std::string line;
            while (std::getline(file, line))
            {
                size_t commaIndex = line.find(',');
                if (commaIndex == std::string::npos)
                {
                    continue;
                }

                std::string fileOui = line.substr(0, commaIndex);
                fileOui.erase(std::remove(fileOui.begin(), fileOui.end(), '-'), fileOui.end());
                fileOui.erase(std::remove(fileOui.begin(), fileOui.end(), ':'), fileOui.end());
                fileOui.erase(std::remove(fileOui.begin(), fileOui.end(), ' '), fileOui.end());
                std::transform(fileOui.begin(), fileOui.end(), fileOui.begin(),
                    [](unsigned char value) { return static_cast<char>(std::toupper(value)); });

                if (fileOui.size() != 6)
                {
                    continue;
                }

                std::string manufacturer = line.substr(commaIndex + 1);
                while (!manufacturer.empty() &&
                       (manufacturer.back() == '\r' || manufacturer.back() == '\n' || manufacturer.back() == ' '))
                {
                    manufacturer.pop_back();
                }

                if (!manufacturer.empty())
                {
                    table.emplace(fileOui, manufacturer);
                }
            }

            NativeLogger::Info("OUI database loaded. Entries=" + std::to_string(table.size()));
        });

        return table;
    }
}

std::string ManufacturerResolver::LookupOui(const std::string& macText)
{
    std::string oui = ExtractOui(macText);
    if (oui.size() != 6)
    {
        return "";
    }

    const auto& database = OuiDatabase();
    auto csvMatch = database.find(oui);
    if (csvMatch != database.end())
    {
        return csvMatch->second;
    }

    const auto& builtIn = BuiltInOuiVendors();
    auto match = builtIn.find(oui);
    return match != builtIn.end() ? match->second : "";
}
