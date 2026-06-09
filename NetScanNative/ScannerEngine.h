#pragma once

#include "NetScanNative.h"

#include <atomic>
#include <cstdint>
#include <string>
#include <vector>

class ScannerEngine
{
public:
    ScannerEngine(
        const NativeScanOptions& options,
        NativeProgressCallback progressCallback,
        NativeAssetCallback assetCallback,
        std::atomic<bool>& cancelRequested);

    int Run();

private:
    NativeScanOptions options_{};
    NativeProgressCallback progressCallback_ = nullptr;
    NativeAssetCallback assetCallback_ = nullptr;
    std::atomic<bool>& cancelRequested_;

    void ScanHost(uint32_t ipAddressNbo, NativeDiscoveredAsset& asset);
    void PopulateTcpResults(uint32_t ipAddressNbo, NativeDiscoveredAsset& asset);
    void PopulateManufacturerBaseline(NativeDiscoveredAsset& asset);
    void ReportProgress(int percentComplete, const std::string& message) const;

    static std::vector<int> BuildPorts(const NativeScanOptions& options);
    static std::string BuildNotes(const NativeDiscoveredAsset& asset);
    static void ApplyStatusTexts(NativeDiscoveredAsset& asset, const NativeScanOptions& options);
    static void LogIdentitySummary(const NativeDiscoveredAsset& asset);
    static void SetText(char* destination, size_t destinationSize, const std::string& value);
    static std::string HostStatusToText(int status);
    static std::string GetUtcNowText();
};
