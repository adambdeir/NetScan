#pragma once

#include <string>

// Resolves a best-effort manufacturer/vendor name from a MAC address OUI (first 3 bytes).
// Lookup order:
//   1. C:\Temp\NetScan\oui.csv   (bundled on first run, format "OUI,Manufacturer")
//   2. A small built-in table for common vendors so the scanner is useful without the CSV.
// The CSV is loaded once into memory. A full manufacturer list is too large to rescan per host.
// A missing CSV is NOT an error. The "file missing" warning is logged only once per process.
class ManufacturerResolver
{
public:
    // Returns the matched manufacturer, or an empty string when the OUI is unknown.
    // macText may use dashes, colons, spaces, or no separators in any case.
    static std::string LookupOui(const std::string& macText);
};
