namespace StarGate.Proposals.G045
{
    public enum NeedKind { Hunger = 0, Thirst = 1 }
    public enum NeedsError { None = 0, InvalidConfig = 1, InvalidDelta = 2, InvalidAmount = 3, InvalidNeed = 4 }

    public struct NeedsConfig
    {
        public readonly int MaxMeter, MaxPenalty;
        public readonly int HungerDrainPerSec, ThirstDrainPerSec, PenaltyPerSec;
        public NeedsConfig(int maxMeter, int maxPenalty, int hungerDrainPerSec, int thirstDrainPerSec, int penaltyPerSec)
        {
            MaxMeter = maxMeter;
            MaxPenalty = maxPenalty;
            HungerDrainPerSec = hungerDrainPerSec;
            ThirstDrainPerSec = thirstDrainPerSec;
            PenaltyPerSec = penaltyPerSec;
        }
        public bool IsValid() { return MaxMeter > 0 && MaxPenalty >= 0 && HungerDrainPerSec >= 0 && ThirstDrainPerSec >= 0 && PenaltyPerSec >= 0; }
    }

    public struct NeedsState
    {
        public readonly bool HungerEnabled, ThirstEnabled;
        public readonly int Hunger, Thirst, Penalty;
        public NeedsState(bool hungerEnabled, bool thirstEnabled, int hunger, int thirst, int penalty)
        {
            HungerEnabled = hungerEnabled;
            ThirstEnabled = thirstEnabled;
            Hunger = hunger;
            Thirst = thirst;
            Penalty = penalty;
        }
    }

    public struct NeedsResult
    {
        public readonly bool Ok;
        public readonly NeedsError Error;
        public readonly NeedsState State;
        public NeedsResult(bool ok, NeedsError error, NeedsState state)
        {
            Ok = ok;
            Error = error;
            State = state;
        }
    }

    public static class NeedsToggle
    {
        public static NeedsResult Create(NeedsConfig config, bool hungerEnabled, bool thirstEnabled)
        {
            if (!config.IsValid()) return Fail(NeedsError.InvalidConfig, default(NeedsState));
            return Ok(new NeedsState(hungerEnabled, thirstEnabled, config.MaxMeter, config.MaxMeter, 0));
        }

        public static NeedsResult SetEnabled(NeedsState state, NeedKind kind, bool enabled)
        {
            if (kind == NeedKind.Hunger)
                return Ok(new NeedsState(enabled, state.ThirstEnabled, state.Hunger, state.Thirst, state.Penalty));
            if (kind == NeedKind.Thirst)
                return Ok(new NeedsState(state.HungerEnabled, enabled, state.Hunger, state.Thirst, state.Penalty));
            return Fail(NeedsError.InvalidNeed, state);
        }

        public static NeedsResult Restore(NeedsState state, NeedsConfig config, NeedKind kind, int amount)
        {
            if (!config.IsValid()) return Fail(NeedsError.InvalidConfig, state);
            if (amount < 0) return Fail(NeedsError.InvalidAmount, state);
            if (kind == NeedKind.Hunger)
                return Ok(new NeedsState(state.HungerEnabled, state.ThirstEnabled, ClampAdd(state.Hunger, amount, config.MaxMeter), state.Thirst, state.Penalty));
            if (kind == NeedKind.Thirst)
                return Ok(new NeedsState(state.HungerEnabled, state.ThirstEnabled, state.Hunger, ClampAdd(state.Thirst, amount, config.MaxMeter), state.Penalty));
            return Fail(NeedsError.InvalidNeed, state);
        }

        public static NeedsResult Step(NeedsState state, NeedsConfig config, int deltaSeconds)
        {
            if (!config.IsValid()) return Fail(NeedsError.InvalidConfig, state);
            if (deltaSeconds < 0) return Fail(NeedsError.InvalidDelta, state);
            if (deltaSeconds == 0) return Ok(state);
            int hunger = state.HungerEnabled ? Drain(state.Hunger, config.HungerDrainPerSec, deltaSeconds) : state.Hunger;
            int thirst = state.ThirstEnabled ? Drain(state.Thirst, config.ThirstDrainPerSec, deltaSeconds) : state.Thirst;
            int penalty = state.Penalty;
            if (state.HungerEnabled && hunger == 0) penalty = AddPenalty(penalty, config.PenaltyPerSec, deltaSeconds, config.MaxPenalty);
            if (state.ThirstEnabled && thirst == 0) penalty = AddPenalty(penalty, config.PenaltyPerSec, deltaSeconds, config.MaxPenalty);
            return Ok(new NeedsState(state.HungerEnabled, state.ThirstEnabled, hunger, thirst, penalty));
        }

        private static int Drain(int current, int rate, int dt)
        {
            if (current <= 0) return 0;
            long loss = (long)rate * (long)dt;
            return loss >= current ? 0 : (int)(current - loss);
        }

        private static int ClampAdd(int current, int amount, int max)
        {
            long sum = (long)(current < 0 ? 0 : current) + (long)amount;
            return sum >= max ? max : (int)sum;
        }

        private static int AddPenalty(int current, int rate, int dt, int max)
        {
            if (current >= max) return max;
            long baseVal = current < 0 ? 0 : current;
            long add = (long)rate * (long)dt;
            long room = (long)max - baseVal;
            return add >= room ? max : (int)(baseVal + add);
        }

        private static NeedsResult Ok(NeedsState state) { return new NeedsResult(true, NeedsError.None, state); }
        private static NeedsResult Fail(NeedsError error, NeedsState state) { return new NeedsResult(false, error, state); }
    }
}
