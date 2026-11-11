#pragma once

#include "NetScanNative.h"

#include <cstdint>
#include <string>
#include <vector>

// Builds the address space for one scan without allocating an entry per host.
// Overlapping targets are merged, exclusions are subtracted, and each host is reached by index
// through a reversible permutation so visit order can be shuffled in constant memory.
struct TargetPlan
{
    bool isValid = false;
    std::string errorMessage;

    struct Interval
    {
        uint32_t firstHostOrder = 0;
        uint32_t lastHostOrder = 0;
    };

    std::vector<Interval> intervals;
    uint64_t hostCount = 0;
    uint64_t shardHostCount = 0;
    uint64_t permuteA = 1;
    uint64_t permuteB = 0;
    uint32_t seedUsed = 0;
    int shardCount = 1;
    int shardIndex = 0;
    bool randomize = false;

    // Dense index in [0, hostCount) -> IPv4 in network byte order.
    uint32_t IpAt(uint64_t denseIndex) const;

    // Visit step -> dense index. Identity when randomization is off.
    uint64_t VisitIndex(uint64_t step) const;

    // Stable across runs and machines. Shard membership does not depend on the shuffle seed.
    bool InShard(uint32_t hostOrder) const;
};

class TargetPlanner
{
public:
    static TargetPlan Build(const NativeScanOptions& options);
};
