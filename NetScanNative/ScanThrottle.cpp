#include "ScanThrottle.h"

#include <algorithm>
#include <chrono>
#include <condition_variable>
#include <mutex>
#include <thread>
#include <unordered_map>

namespace
{
    struct Bucket
    {
        double tokens = 0;
        double rate = 0;
        double burst = 0;
        long long updatedMs = 0;
    };

    struct ThrottleState
    {
        std::mutex mutex;
        std::condition_variable slotsChanged;
        Bucket global{};
        std::unordered_map<uint32_t, Bucket> per24;
        int per24Rate = 250;
        int slotsAvailable = 0;
        int slotsCapacity = 0;
        bool slotsEnabled = false;
        int configuredMaxRate = 0;
        int minRate = 0;
        int windowSamples = 0;
        int windowTimeouts = 0;
        int answeredTotal = 0;
        std::atomic<bool>* cancel = nullptr;
        std::atomic<uint64_t> probes{ 0 };
        std::atomic<int> globalRateSnapshot{ 0 };
    };

    ThrottleState& State()
    {
        static ThrottleState state;
        return state;
    }

    long long NowMs()
    {
        return std::chrono::duration_cast<std::chrono::milliseconds>(
            std::chrono::steady_clock::now().time_since_epoch()).count();
    }

    // Network-order IPv4: mask the host octet so the key is the /24, on either endianness.
    uint32_t Subnet24(uint32_t ipAddressNbo)
    {
        unsigned char* octets = reinterpret_cast<unsigned char*>(&ipAddressNbo);
        octets[3] = 0;
        return ipAddressNbo;
    }

    bool IsCancelled()
    {
        std::atomic<bool>* cancel = State().cancel;
        return cancel != nullptr && cancel->load();
    }

    void Refill(Bucket& bucket, long long nowMs)
    {
        if (bucket.rate <= 0)
        {
            return;
        }

        double elapsedSeconds = static_cast<double>(nowMs - bucket.updatedMs) / 1000.0;
        if (elapsedSeconds < 0)
        {
            elapsedSeconds = 0;
        }

        bucket.updatedMs = nowMs;
        bucket.tokens = std::min(bucket.burst, bucket.tokens + (elapsedSeconds * bucket.rate));
    }

    int WaitMilliseconds(const Bucket& bucket)
    {
        if (bucket.rate <= 0)
        {
            return 1;
        }

        double missing = 1.0 - bucket.tokens;
        if (missing < 0)
        {
            missing = 0;
        }

        int waitMs = static_cast<int>((missing / bucket.rate) * 1000.0);
        return std::max(1, std::min(waitMs, 50));
    }

    bool TryTake(Bucket& bucket, long long nowMs)
    {
        Refill(bucket, nowMs);
        if (bucket.tokens < 1.0)
        {
            return false;
        }

        bucket.tokens -= 1.0;
        return true;
    }
}

ScanThrottle& ScanThrottle::Instance()
{
    static ScanThrottle throttle;
    return throttle;
}

void ScanThrottle::Configure(int globalProbesPerSecond, int per24ProbesPerSecond, int maxInFlightHosts, std::atomic<bool>* cancel)
{
    ThrottleState& state = State();
    std::lock_guard<std::mutex> lock(state.mutex);

    state.cancel = cancel;
    state.probes.store(0);
    state.per24.clear();
    state.windowSamples = 0;
    state.windowTimeouts = 0;
    state.answeredTotal = 0;

    int globalRate = globalProbesPerSecond <= 0 ? 2000 : std::clamp(globalProbesPerSecond, 10, 50000);
    state.per24Rate = per24ProbesPerSecond <= 0 ? 250 : std::clamp(per24ProbesPerSecond, 5, 20000);
    state.configuredMaxRate = globalRate;
    state.minRate = std::max(25, globalRate / 20);

    long long now = NowMs();
    state.global.rate = globalRate;
    state.global.burst = globalRate;
    state.global.tokens = static_cast<double>(globalRate);
    state.global.updatedMs = now;
    state.globalRateSnapshot.store(globalRate);

    int slots = maxInFlightHosts <= 0 ? 64 : std::clamp(maxInFlightHosts, 1, 256);
    state.slotsCapacity = slots;
    state.slotsAvailable = slots;
    state.slotsEnabled = true;
    state.slotsChanged.notify_all();
}

void ScanThrottle::Reset()
{
    ThrottleState& state = State();
    std::lock_guard<std::mutex> lock(state.mutex);
    state.cancel = nullptr;
    state.global = Bucket{};
    state.per24.clear();
    state.slotsEnabled = false;
    state.slotsAvailable = 0;
    state.slotsCapacity = 0;
    state.configuredMaxRate = 0;
    state.globalRateSnapshot.store(0);
    state.slotsChanged.notify_all();
}

bool ScanThrottle::AcquireProbe(uint32_t ipAddressNbo)
{
    ThrottleState& state = State();
    if (state.globalRateSnapshot.load() <= 0)
    {
        state.probes.fetch_add(1);
        return !IsCancelled();
    }

    const uint32_t subnetKey = Subnet24(ipAddressNbo);
    while (!IsCancelled())
    {
        int waitMs = 1;
        bool tookGlobal = false;
        {
            std::lock_guard<std::mutex> lock(state.mutex);
            if (state.global.rate <= 0)
            {
                state.probes.fetch_add(1);
                return true;
            }

            tookGlobal = TryTake(state.global, NowMs());
            if (!tookGlobal)
            {
                waitMs = WaitMilliseconds(state.global);
            }
        }

        if (!tookGlobal)
        {
            std::this_thread::sleep_for(std::chrono::milliseconds(waitMs));
            continue;
        }

        bool tookSubnet = false;
        {
            std::lock_guard<std::mutex> lock(state.mutex);
            Bucket& subnet = state.per24[subnetKey];
            if (subnet.rate <= 0)
            {
                long long now = NowMs();
                subnet.rate = state.per24Rate;
                subnet.burst = state.per24Rate;
                subnet.tokens = state.per24Rate;
                subnet.updatedMs = now;
            }

            tookSubnet = TryTake(subnet, NowMs());
            if (!tookSubnet)
            {
                waitMs = WaitMilliseconds(subnet);
            }
        }

        if (tookSubnet)
        {
            state.probes.fetch_add(1);
            return true;
        }

        {
            std::lock_guard<std::mutex> lock(state.mutex);
            state.global.tokens = std::min(state.global.burst, state.global.tokens + 1.0);
        }

        std::this_thread::sleep_for(std::chrono::milliseconds(waitMs));
    }

    return false;
}

bool ScanThrottle::AcquireHostSlot()
{
    ThrottleState& state = State();
    std::unique_lock<std::mutex> lock(state.mutex);
    if (!state.slotsEnabled)
    {
        return !IsCancelled();
    }

    while (state.slotsAvailable <= 0)
    {
        if (IsCancelled())
        {
            return false;
        }

        state.slotsChanged.wait_for(lock, std::chrono::milliseconds(100));
        if (!state.slotsEnabled)
        {
            return !IsCancelled();
        }
    }

    if (IsCancelled())
    {
        return false;
    }

    --state.slotsAvailable;
    return true;
}

void ScanThrottle::ReleaseHostSlot()
{
    ThrottleState& state = State();
    std::lock_guard<std::mutex> lock(state.mutex);
    if (!state.slotsEnabled)
    {
        return;
    }

    if (state.slotsAvailable < state.slotsCapacity)
    {
        ++state.slotsAvailable;
    }

    state.slotsChanged.notify_one();
}

void ScanThrottle::RecordConnectResult(bool timedOut)
{
    ThrottleState& state = State();
    std::lock_guard<std::mutex> lock(state.mutex);
    if (state.configuredMaxRate <= 0 || state.global.rate <= 0)
    {
        return;
    }

    ++state.windowSamples;
    if (timedOut)
    {
        ++state.windowTimeouts;
    }
    else
    {
        ++state.answeredTotal;
    }

    if (state.windowSamples < 64)
    {
        return;
    }

    double timeoutRatio = static_cast<double>(state.windowTimeouts) / static_cast<double>(state.windowSamples);
    double rate = state.global.rate;

    // An empty subnet is mostly timeouts and keeps the operator's rate. Slow down only after live
    // answers have been seen and the latest window collapses into timeouts.
    if (state.answeredTotal > 16 && timeoutRatio > 0.50 && rate > state.minRate)
    {
        rate = std::max<double>(state.minRate, rate * 0.70);
    }
    else if (state.answeredTotal > 0 && timeoutRatio < 0.10 && rate < state.configuredMaxRate)
    {
        rate = std::min<double>(state.configuredMaxRate, rate * 1.25);
    }

    state.global.rate = rate;
    state.global.burst = rate;
    if (state.global.tokens > rate)
    {
        state.global.tokens = rate;
    }

    state.globalRateSnapshot.store(static_cast<int>(rate));
    state.windowSamples = 0;
    state.windowTimeouts = 0;
}

uint64_t ScanThrottle::ProbeCount() const
{
    return State().probes.load();
}

int ScanThrottle::CurrentGlobalRate() const
{
    int snapshot = State().globalRateSnapshot.load();
    return snapshot <= 0 ? 0 : snapshot;
}
