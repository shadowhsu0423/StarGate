using System;

namespace StarGate.Proposals.G047
{
    public enum OxygenAlert { Normal = 0, Low = 1, Critical = 2, Depleted = 3 }
    public enum OxygenStepStatus { Applied = 0, DuplicateIgnored = 1, InvalidInput = 2 }

    public sealed class OxygenConfig
    {
        public double MaxOxygen { get; private set; }
        public double DrainPerSecond { get; private set; }
        public double RefillPerSecond { get; private set; }
        public double LowWarningRatio { get; private set; }
        public double CriticalWarningRatio { get; private set; }
        public double SuffocationDamagePerSecond { get; private set; }
        private OxygenConfig(double maxO2, double drain, double refill, double low, double crit, double dps)
        {
            MaxOxygen = maxO2; DrainPerSecond = drain; RefillPerSecond = refill;
            LowWarningRatio = low; CriticalWarningRatio = crit; SuffocationDamagePerSecond = dps;
        }
        public static bool TryCreate(double maxOxygen, double drainPerSecond, double refillPerSecond,
            double lowWarningRatio, double criticalWarningRatio, double suffocationDamagePerSecond, out OxygenConfig config)
        {
            config = null;
            if (!IsFinite(maxOxygen) || maxOxygen <= 0.0 || !IsFinite(drainPerSecond) || drainPerSecond < 0.0 ||
                !IsFinite(refillPerSecond) || refillPerSecond < 0.0 || !IsFinite(lowWarningRatio) ||
                !IsFinite(criticalWarningRatio) || criticalWarningRatio <= 0.0 || lowWarningRatio <= criticalWarningRatio ||
                lowWarningRatio >= 1.0 || !IsFinite(suffocationDamagePerSecond) || suffocationDamagePerSecond < 0.0) return false;
            config = new OxygenConfig(maxOxygen, drainPerSecond, refillPerSecond, lowWarningRatio, criticalWarningRatio, suffocationDamagePerSecond);
            return true;
        }
        internal static bool IsFinite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    public struct OxygenState
    {
        public double CurrentOxygen { get; private set; }
        public OxygenAlert Alert { get; private set; }
        public bool IsUnderwater { get; private set; }
        public long LastSequenceId { get; private set; }
        public OxygenState(double currentOxygen, OxygenAlert alert, bool isUnderwater, long lastSequenceId) : this()
        { CurrentOxygen = currentOxygen; Alert = alert; IsUnderwater = isUnderwater; LastSequenceId = lastSequenceId; }
    }

    public struct OxygenStepResult
    {
        public OxygenStepStatus Status { get; private set; }
        public OxygenState State { get; private set; }
        public double SuffocationDamage { get; private set; }
        public bool AlertChanged { get; private set; }
        public OxygenStepResult(OxygenStepStatus status, OxygenState state, double suffocationDamage, bool alertChanged) : this()
        { Status = status; State = state; SuffocationDamage = suffocationDamage; AlertChanged = alertChanged; }
    }

    public static class OxygenTank
    {
        public static OxygenState CreateInitialState(OxygenConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            return new OxygenState(config.MaxOxygen, OxygenAlert.Normal, false, 0L);
        }
        public static OxygenAlert EvaluateAlert(OxygenConfig config, double oxygen)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (oxygen <= 0.0) return OxygenAlert.Depleted;
            double ratio = oxygen / config.MaxOxygen;
            if (ratio <= config.CriticalWarningRatio) return OxygenAlert.Critical;
            return (ratio <= config.LowWarningRatio) ? OxygenAlert.Low : OxygenAlert.Normal;
        }
        public static OxygenStepResult Step(OxygenConfig config, OxygenState state, long sequenceId,
            double deltaSeconds, bool isUnderwater, bool hasAirSupply)
        {
            if (!IsValidCall(config, state, sequenceId, deltaSeconds)) return new OxygenStepResult(OxygenStepStatus.InvalidInput, state, 0.0, false);
            if (sequenceId <= state.LastSequenceId) return new OxygenStepResult(OxygenStepStatus.DuplicateIgnored, state, 0.0, false);
            double next = state.CurrentOxygen, damage = 0.0;
            if (!isUnderwater || hasAirSupply)
            {
                if (config.RefillPerSecond > 0.0 && next < config.MaxOxygen)
                {
                    double missing = config.MaxOxygen - next;
                    next = (deltaSeconds >= missing / config.RefillPerSecond)
                        ? config.MaxOxygen : Math.Min(config.MaxOxygen, next + (config.RefillPerSecond * deltaSeconds));
                }
            }
            else
            {
                double suffocateSec = 0.0;
                if (config.DrainPerSecond > 0.0)
                {
                    double toEmpty = next / config.DrainPerSecond;
                    if (deltaSeconds >= toEmpty) { next = 0.0; suffocateSec = deltaSeconds - toEmpty; }
                    else { next = Math.Max(0.0, next - (config.DrainPerSecond * deltaSeconds)); }
                }
                else if (next <= 0.0) { suffocateSec = deltaSeconds; }
                if (suffocateSec > 0.0 && config.SuffocationDamagePerSecond > 0.0)
                {
                    if (suffocateSec > double.MaxValue / config.SuffocationDamagePerSecond)
                        return new OxygenStepResult(OxygenStepStatus.InvalidInput, state, 0.0, false);
                    damage = suffocateSec * config.SuffocationDamagePerSecond;
                }
            }
            OxygenAlert alert = EvaluateAlert(config, next);
            return new OxygenStepResult(OxygenStepStatus.Applied, new OxygenState(next, alert, isUnderwater, sequenceId), damage, alert != state.Alert);
        }
        public static OxygenStepResult RefillInstant(OxygenConfig config, OxygenState state, long sequenceId, double amount)
        {
            if (!IsValidCall(config, state, sequenceId, amount)) return new OxygenStepResult(OxygenStepStatus.InvalidInput, state, 0.0, false);
            if (sequenceId <= state.LastSequenceId) return new OxygenStepResult(OxygenStepStatus.DuplicateIgnored, state, 0.0, false);
            double missing = config.MaxOxygen - state.CurrentOxygen;
            double next = (amount >= missing) ? config.MaxOxygen : Math.Min(config.MaxOxygen, state.CurrentOxygen + amount);
            OxygenAlert alert = EvaluateAlert(config, next);
            return new OxygenStepResult(OxygenStepStatus.Applied, new OxygenState(next, alert, state.IsUnderwater, sequenceId), 0.0, alert != state.Alert);
        }
        private static bool IsValidCall(OxygenConfig config, OxygenState state, long sequenceId, double value)
        {
            return config != null && sequenceId > 0L && OxygenConfig.IsFinite(value) && value >= 0.0 &&
                OxygenConfig.IsFinite(state.CurrentOxygen) && state.CurrentOxygen >= 0.0 &&
                state.CurrentOxygen <= config.MaxOxygen && state.LastSequenceId >= 0L;
        }
    }
}
