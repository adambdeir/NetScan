#include "TargetPlanner.h"

#include "IpRangeHelper.h"

#include <algorithm>
#include <chrono>

namespace
{
    std::string Trim(const std::string& value)
    {
        size_t start = value.find_first_not_of(" \t\r\n");
        size_t end = value.find_last_not_of(" \t\r\n");
        return start == std::string::npos ? std::string() : value.substr(start, end - start + 1);
    }

    std::vector<std::string> SplitList(const std::string& text)
    {
        std::vector<std::string> parts;
        std::string current;
        for (char ch : text)
        {
            if (ch == ',' || ch == ';' || ch == '\n' || ch == '\r')
            {
                std::string token = Trim(current);
                if (!token.empty())
                {
                    parts.push_back(token);
                }

                current.clear();
                continue;
            }

            current.push_back(ch);
        }

        std::string token = Trim(current);
        if (!token.empty())
        {
            parts.push_back(token);
        }

        return parts;
    }

    uint64_t Gcd(uint64_t left, uint64_t right)
    {
        while (right != 0)
        {
            uint64_t next = left % right;
            left = right;
            right = next;
        }

        return left;
    }

    uint64_t IntervalLength(const TargetPlan::Interval& interval)
    {
        return static_cast<uint64_t>(interval.lastHostOrder) - interval.firstHostOrder + 1;
    }

    std::vector<TargetPlan::Interval> Normalize(std::vector<TargetPlan::Interval> intervals)
    {
        if (intervals.empty())
        {
            return intervals;
        }

        std::sort(intervals.begin(), intervals.end(), [](const TargetPlan::Interval& left, const TargetPlan::Interval& right)
        {
            if (left.firstHostOrder != right.firstHostOrder)
            {
                return left.firstHostOrder < right.firstHostOrder;
            }

            return left.lastHostOrder < right.lastHostOrder;
        });

        std::vector<TargetPlan::Interval> merged;
        TargetPlan::Interval current = intervals.front();
        for (size_t index = 1; index < intervals.size(); ++index)
        {
            const TargetPlan::Interval& next = intervals[index];
            uint64_t currentLast = current.lastHostOrder;
            if (static_cast<uint64_t>(next.firstHostOrder) <= currentLast + 1)
            {
                if (next.lastHostOrder > current.lastHostOrder)
                {
                    current.lastHostOrder = next.lastHostOrder;
                }

                continue;
            }

            merged.push_back(current);
            current = next;
        }

        merged.push_back(current);
        return merged;
    }

    std::vector<TargetPlan::Interval> Subtract(
        const std::vector<TargetPlan::Interval>& includes,
        const std::vector<TargetPlan::Interval>& excludes)
    {
        std::vector<TargetPlan::Interval> result;
        for (const TargetPlan::Interval& include : includes)
        {
            uint64_t cursor = include.firstHostOrder;
            uint64_t end = include.lastHostOrder;
            bool covered = false;

            for (const TargetPlan::Interval& exclude : excludes)
            {
                if (static_cast<uint64_t>(exclude.lastHostOrder) < cursor || static_cast<uint64_t>(exclude.firstHostOrder) > end)
                {
                    continue;
                }

                if (static_cast<uint64_t>(exclude.firstHostOrder) > cursor)
                {
                    result.push_back(TargetPlan::Interval{
                        static_cast<uint32_t>(cursor),
                        static_cast<uint32_t>(exclude.firstHostOrder - 1) });
                }

                if (static_cast<uint64_t>(exclude.lastHostOrder) >= end)
                {
                    covered = true;
                    break;
                }

                cursor = static_cast<uint64_t>(exclude.lastHostOrder) + 1;
            }

            if (!covered && cursor <= end)
            {
                result.push_back(TargetPlan::Interval{ static_cast<uint32_t>(cursor), static_cast<uint32_t>(end) });
            }
        }

        return Normalize(result);
    }

    bool AppendIntervals(const std::string& token, bool skipNetworkAndBroadcast, std::vector<TargetPlan::Interval>& output, std::string& error)
    {
        HostInterval parsed{};
        if (!IpRangeHelper::TryParseHostInterval(token, skipNetworkAndBroadcast, parsed, error))
        {
            return false;
        }

        output.push_back(TargetPlan::Interval{ parsed.firstHostOrder, parsed.lastHostOrder });
        return true;
    }

    uint64_t ChooseMultiplier(uint64_t count, uint64_t seed)
    {
        if (count <= 1)
        {
            return 1;
        }

        uint64_t multiplier = (seed % (count - 1));
        multiplier |= 1ULL;
        if (multiplier == 0 || multiplier >= count)
        {
            multiplier = 1;
        }

        uint64_t guard = 0;
        while (Gcd(multiplier, count) != 1 && guard++ < count)
        {
            multiplier += 2;
            if (multiplier >= count)
            {
                multiplier = 1;
            }
        }

        return multiplier;
    }

    uint32_t MixHost(uint32_t value)
    {
        value ^= value >> 16;
        value *= 0x7feb352du;
        value ^= value >> 15;
        value *= 0x846ca68bu;
        value ^= value >> 16;
        return value;
    }

    uint64_t CountHosts(const std::vector<TargetPlan::Interval>& intervals)
    {
        uint64_t total = 0;
        for (const TargetPlan::Interval& interval : intervals)
        {
            total += IntervalLength(interval);
        }

        return total;
    }
}

uint32_t TargetPlan::IpAt(uint64_t denseIndex) const
{
    for (const Interval& interval : intervals)
    {
        uint64_t length = IntervalLength(interval);
        if (denseIndex < length)
        {
            return IpRangeHelper::HostOrderToNetworkOrder(interval.firstHostOrder + static_cast<uint32_t>(denseIndex));
        }

        denseIndex -= length;
    }

    return 0;
}

uint64_t TargetPlan::VisitIndex(uint64_t step) const
{
    if (!randomize || hostCount <= 1)
    {
        return step;
    }

    return (permuteA * step + permuteB) % hostCount;
}

bool TargetPlan::InShard(uint32_t hostOrder) const
{
    if (shardCount <= 1)
    {
        return true;
    }

    return static_cast<int>(MixHost(hostOrder) % static_cast<uint32_t>(shardCount)) == shardIndex;
}

TargetPlan TargetPlanner::Build(const NativeScanOptions& options)
{
    TargetPlan plan;
    std::vector<TargetPlan::Interval> includes;
    std::vector<TargetPlan::Interval> excludes;
    std::string error;

    if (!AppendIntervals(options.subnetCidr, true, includes, error))
    {
        plan.errorMessage = error.empty() ? "Primary target could not be parsed." : error;
        return plan;
    }

    for (const std::string& token : SplitList(options.additionalTargets))
    {
        if (!AppendIntervals(token, true, includes, error))
        {
            plan.errorMessage = "Additional target '" + token + "' could not be parsed. " + error;
            return plan;
        }
    }

    for (const std::string& token : SplitList(options.exclusions))
    {
        // Exclusions remove the whole block, including a CIDR's network and broadcast addresses.
        if (!AppendIntervals(token, false, excludes, error))
        {
            plan.errorMessage = "Exclusion '" + token + "' could not be parsed. " + error;
            return plan;
        }
    }

    includes = Normalize(includes);
    excludes = Normalize(excludes);
    plan.intervals = excludes.empty() ? includes : Subtract(includes, excludes);
    plan.hostCount = CountHosts(plan.intervals);

    if (plan.hostCount == 0)
    {
        plan.errorMessage = "Nothing to scan after CIDR merging and exclusions.";
        return plan;
    }

    if (plan.hostCount > IpRangeHelper::MaxHostAddresses)
    {
        plan.errorMessage = "Target covers " + std::to_string(plan.hostCount) +
            " addresses. The scanner allows up to " + std::to_string(IpRangeHelper::MaxHostAddresses) + " per scan.";
        return plan;
    }

    plan.shardCount = options.shardCount <= 0 ? 1 : options.shardCount;
    plan.shardIndex = options.shardIndex < 0 ? 0 : options.shardIndex;
    if (plan.shardCount > 256)
    {
        plan.errorMessage = "Shard count must be between 1 and 256.";
        return plan;
    }

    if (plan.shardIndex >= plan.shardCount)
    {
        plan.errorMessage = "Shard index must be smaller than the shard count.";
        return plan;
    }

    plan.randomize = options.randomizeOrder == 1;
    uint32_t seed = static_cast<uint32_t>(options.randomSeed);
    if (plan.randomize && seed == 0)
    {
        seed = static_cast<uint32_t>(std::chrono::high_resolution_clock::now().time_since_epoch().count());
        if (seed == 0)
        {
            seed = 1;
        }
    }

    plan.seedUsed = seed;
    plan.permuteA = ChooseMultiplier(plan.hostCount, seed == 0 ? 1 : seed);
    plan.permuteB = plan.hostCount <= 1 ? 0 : (static_cast<uint64_t>(seed) * 0x9E3779B97F4A7C15ULL) % plan.hostCount;

    plan.shardHostCount = 0;
    for (const TargetPlan::Interval& interval : plan.intervals)
    {
        for (uint64_t host = interval.firstHostOrder; host <= interval.lastHostOrder; ++host)
        {
            if (plan.InShard(static_cast<uint32_t>(host)))
            {
                ++plan.shardHostCount;
            }

            if (host == 0xFFFFFFFFull)
            {
                break;
            }
        }
    }

    if (plan.shardHostCount == 0)
    {
        plan.errorMessage = "This shard does not contain any addresses from the merged target.";
        return plan;
    }

    plan.isValid = true;
    return plan;
}
