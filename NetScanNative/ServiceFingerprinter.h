#pragma once

#include "NetScanNative.h"

// Classifies a device from banners and identity text the scan already collected.
// This does not send extra probes. It only names products that are visible in those responses.
class ServiceFingerprinter
{
public:
    static void Apply(NativeDiscoveredAsset& asset);
};
