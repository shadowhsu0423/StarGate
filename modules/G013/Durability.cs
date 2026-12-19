using System;

namespace StarGate.Proposals.Durability
{
    public enum DurabilityStatus { Active, AutoUnequipped, Destroyed }
    public enum DurabilityError { None, InvalidInput, AlreadyDestroyed, RepairLimitReached, AlreadyAtMax }

    public sealed class DurabilityConfig
    {
        public readonly int MaxDurabilityLimit;
        public readonly int MaxDeltaPerOp;

        public DurabilityConfig(int maxDurabilityLimit, int maxDeltaPerOp)
        {
            if (maxDurabilityLimit <= 0 || maxDeltaPerOp <= 0 || maxDeltaPerOp > maxDurabilityLimit)
            {
                throw new ArgumentOutOfRangeException("maxDurabilityLimit");
            }
            MaxDurabilityLimit = maxDurabilityLimit;
            MaxDeltaPerOp = maxDeltaPerOp;
        }
    }

    public struct DurabilityState
    {
        public readonly int Current, Max, RepairCount, MaxRepairs, AutoUnequipThreshold;
        public readonly bool IsUnbreakable, AutoUnequip, IsEquipped;
        public readonly DurabilityStatus Status;
        public bool IsDestroyed { get { return Status == DurabilityStatus.Destroyed; } }

        internal DurabilityState(int current, int max, int repairCount, int maxRepairs, bool isUnbreakable, bool autoUnequip, int autoUnequipThreshold, bool isEquipped, DurabilityStatus status)
        {
            Current = current; Max = max; RepairCount = repairCount; MaxRepairs = maxRepairs;
            IsUnbreakable = isUnbreakable; AutoUnequip = autoUnequip; AutoUnequipThreshold = autoUnequipThreshold;
            IsEquipped = isEquipped; Status = status;
        }
    }

    public struct DurabilityResult
    {
        public readonly bool Success;
        public readonly DurabilityError Error;
        public readonly DurabilityState State;
        public readonly int AppliedDelta;

        public DurabilityResult(bool success, DurabilityError error, DurabilityState state, int appliedDelta)
        {
            Success = success; Error = error; State = state; AppliedDelta = appliedDelta;
        }
    }

    public static class DurabilityRules
    {
        public static DurabilityResult Create(DurabilityConfig config, int max, int maxRepairs, bool isUnbreakable, bool autoUnequip, int autoUnequipThreshold, bool isEquipped)
        {
            if (config == null || max <= 0 || max > config.MaxDurabilityLimit || maxRepairs < -1)
                return new DurabilityResult(false, DurabilityError.InvalidInput, default(DurabilityState), 0);
            if (autoUnequip && (autoUnequipThreshold < 1 || autoUnequipThreshold >= max))
                return new DurabilityResult(false, DurabilityError.InvalidInput, default(DurabilityState), 0);
            DurabilityState s = new DurabilityState(max, max, 0, maxRepairs, isUnbreakable, autoUnequip, autoUnequip ? autoUnequipThreshold : 0, isEquipped, DurabilityStatus.Active);
            return new DurabilityResult(true, DurabilityError.None, s, 0);
        }

        public static DurabilityResult ApplyDamage(DurabilityConfig config, DurabilityState state, int amount)
        {
            if (config == null || amount <= 0 || amount > config.MaxDeltaPerOp)
                return new DurabilityResult(false, DurabilityError.InvalidInput, state, 0);
            if (state.IsDestroyed)
                return new DurabilityResult(false, DurabilityError.AlreadyDestroyed, state, 0);
            if (state.IsUnbreakable)
                return new DurabilityResult(true, DurabilityError.None, state, 0);
            long raw = (long)state.Current - (long)amount;
            if (state.AutoUnequip && state.IsEquipped && raw <= state.AutoUnequipThreshold)
            {
                int clamped = state.AutoUnequipThreshold;
                int delta = state.Current > clamped ? state.Current - clamped : 0;
                DurabilityState u = new DurabilityState(clamped, state.Max, state.RepairCount, state.MaxRepairs, false, true, clamped, false, DurabilityStatus.AutoUnequipped);
                return new DurabilityResult(true, DurabilityError.None, u, delta);
            }
            if (raw <= 0)
            {
                DurabilityState d = new DurabilityState(0, state.Max, state.RepairCount, state.MaxRepairs, false, state.AutoUnequip, state.AutoUnequipThreshold, false, DurabilityStatus.Destroyed);
                return new DurabilityResult(true, DurabilityError.None, d, state.Current);
            }
            DurabilityState a = new DurabilityState((int)raw, state.Max, state.RepairCount, state.MaxRepairs, false, state.AutoUnequip, state.AutoUnequipThreshold, state.IsEquipped, state.Status);
            return new DurabilityResult(true, DurabilityError.None, a, amount);
        }

        public static DurabilityResult Repair(DurabilityConfig config, DurabilityState state, int amount)
        {
            if (config == null || amount <= 0 || amount > config.MaxDeltaPerOp)
                return new DurabilityResult(false, DurabilityError.InvalidInput, state, 0);
            if (state.IsDestroyed)
                return new DurabilityResult(false, DurabilityError.AlreadyDestroyed, state, 0);
            if (state.MaxRepairs >= 0 && state.RepairCount >= state.MaxRepairs)
                return new DurabilityResult(false, DurabilityError.RepairLimitReached, state, 0);
            if (state.Current >= state.Max)
                return new DurabilityResult(false, DurabilityError.AlreadyAtMax, state, 0);
            long raw = (long)state.Current + (long)amount;
            int next = raw > state.Max ? state.Max : (int)raw;
            DurabilityState r = new DurabilityState(next, state.Max, state.RepairCount + 1, state.MaxRepairs, state.IsUnbreakable, state.AutoUnequip, state.AutoUnequipThreshold, state.IsEquipped, DurabilityStatus.Active);
            return new DurabilityResult(true, DurabilityError.None, r, next - state.Current);
        }
    }
}
