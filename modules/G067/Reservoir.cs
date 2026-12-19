using System;

namespace StarGate.Proposals.G067
{
    public enum StepStatus
    {
        Ok, DuplicateIgnored, InvalidConfig, InvalidState, InvalidInput, InvalidTick, ArithmeticOverflow
    }

    public struct ReservoirConfig
    {
        public readonly long Capacity;
        public ReservoirConfig(long capacity) { Capacity = capacity; }
    }

    public struct DrainChannel
    {
        public readonly long MaxRate;
        public readonly int Weight;
        public DrainChannel(long maxRate, int weight) { MaxRate = maxRate; Weight = weight; }
    }

    public struct ReservoirState
    {
        public readonly long Stored;
        public readonly long LastTickId;
        public readonly bool HasTick;
        public ReservoirState(long stored, long lastTickId, bool hasTick)
        {
            Stored = stored; LastTickId = lastTickId; HasTick = hasTick;
        }
    }

    public struct StepResult
    {
        public readonly StepStatus Status;
        public readonly ReservoirState NextState;
        public readonly long[] ChannelOutflows;
        public readonly long UncontrolledSpill;
        public StepResult(StepStatus status, ReservoirState nextState, long[] channelOutflows, long uncontrolledSpill)
        {
            Status = status; NextState = nextState; ChannelOutflows = channelOutflows; UncontrolledSpill = uncontrolledSpill;
        }
    }

    public static class Reservoir
    {
        public static StepResult Step(
            ReservoirState state, ReservoirConfig config, DrainChannel[] channels, long tickId, long inflow)
        {
            if (config.Capacity <= 0) return Fail(StepStatus.InvalidConfig, state);
            if (state.Stored < 0 || state.Stored > config.Capacity) return Fail(StepStatus.InvalidState, state);
            if (inflow < 0 || channels == null) return Fail(StepStatus.InvalidInput, state);
            for (int i = 0; i < channels.Length; i++)
            {
                if (channels[i].MaxRate < 0 || channels[i].Weight < 0) return Fail(StepStatus.InvalidInput, state);
            }
            if (state.HasTick)
            {
                if (tickId < state.LastTickId) return Fail(StepStatus.InvalidTick, state);
                if (tickId == state.LastTickId) return new StepResult(StepStatus.DuplicateIgnored, state, new long[channels.Length], 0);
            }
            if (inflow > long.MaxValue - state.Stored) return Fail(StepStatus.ArithmeticOverflow, state);

            long total = state.Stored + inflow;
            long[] outflows = new long[channels.Length];
            if (total <= config.Capacity) return new StepResult(StepStatus.Ok, new ReservoirState(total, tickId, true), outflows, 0);

            long remaining = total - config.Capacity;
            Allocate(channels, outflows, ref remaining);
            return new StepResult(StepStatus.Ok, new ReservoirState(config.Capacity, tickId, true), outflows, remaining);
        }

        private static void Allocate(DrainChannel[] channels, long[] outflows, ref long remaining)
        {
            while (remaining > 0)
            {
                long totalWeight = 0;
                for (int i = 0; i < channels.Length; i++)
                {
                    if (channels[i].Weight > 0 && outflows[i] < channels[i].MaxRate) totalWeight += channels[i].Weight;
                }
                if (totalWeight == 0) break;

                long distributed = 0;
                long basePool = remaining;
                for (int i = 0; i < channels.Length && remaining > 0; i++)
                {
                    long headroom = channels[i].MaxRate - outflows[i];
                    if (channels[i].Weight <= 0 || headroom <= 0) continue;
                    long share = (long)(((decimal)basePool * channels[i].Weight) / totalWeight);
                    if (share > headroom) share = headroom;
                    if (share > remaining) share = remaining;
                    outflows[i] += share;
                    remaining -= share;
                    distributed += share;
                }
                if (distributed == 0)
                {
                    for (int i = 0; i < channels.Length && remaining > 0; i++)
                    {
                        if (channels[i].Weight > 0 && outflows[i] < channels[i].MaxRate)
                        {
                            outflows[i] += 1;
                            remaining -= 1;
                        }
                    }
                }
            }
        }

        private static StepResult Fail(StepStatus status, ReservoirState state) { return new StepResult(status, state, new long[0], 0); }
    }
}
