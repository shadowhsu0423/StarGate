using System;

namespace StarGate.Proposals.G056
{
    public enum GearEvalError { None, InvalidConfig, InvalidStats, InvalidBasePower, InvalidItemKey }

    public sealed class GearPenaltyConfig
    {
        public double UnderStatMaxCap { get; private set; }
        public double MinEffectFloor { get; private set; }
        public double PenaltySlope { get; private set; }

        public GearPenaltyConfig(double underStatMaxCap, double minEffectFloor, double penaltySlope)
        {
            UnderStatMaxCap = underStatMaxCap;
            MinEffectFloor = minEffectFloor;
            PenaltySlope = penaltySlope;
        }

        public bool IsValid()
        {
            return IsFinite(UnderStatMaxCap) && IsFinite(MinEffectFloor) && IsFinite(PenaltySlope)
                && UnderStatMaxCap > 0.0 && UnderStatMaxCap <= 1.0
                && MinEffectFloor >= 0.0 && MinEffectFloor <= UnderStatMaxCap && PenaltySlope >= 0.0;
        }

        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
    }

    public struct GearEvalResult
    {
        public bool AllowEquip;
        public bool IsUnderStat;
        public double EffectCap;
        public int EffectivePower;
        public int MaxDeficit;
        public string HintKey;
        public GearEvalError Error;
    }

    public static class GearPenaltyEvaluator
    {
        public static bool TryEvaluate(int[] playerStats, int[] requiredStats, int basePower,
            GearPenaltyConfig config, out GearEvalResult result)
        {
            result = new GearEvalResult();
            result.HintKey = "hint.gear.invalid_input";
            if (config == null || !config.IsValid()) { result.Error = GearEvalError.InvalidConfig; return false; }
            if (playerStats == null || requiredStats == null || playerStats.Length == 0 || playerStats.Length != requiredStats.Length)
            { result.Error = GearEvalError.InvalidStats; return false; }
            if (basePower < 0) { result.Error = GearEvalError.InvalidBasePower; return false; }

            bool isUnderStat = false;
            long maxDeficit = 0L;
            double maxRatio = 0.0;
            for (int i = 0; i < playerStats.Length; i++)
            {
                if (playerStats[i] < 0 || requiredStats[i] < 0) { result.Error = GearEvalError.InvalidStats; return false; }
                if (requiredStats[i] > 0 && playerStats[i] < requiredStats[i])
                {
                    isUnderStat = true;
                    long deficit = (long)requiredStats[i] - (long)playerStats[i];
                    if (deficit > maxDeficit) maxDeficit = deficit;
                    double ratio = (double)deficit / (double)requiredStats[i];
                    if (ratio > maxRatio) maxRatio = ratio;
                }
            }

            double cap = 1.0;
            string hint = "hint.gear.ok";
            if (isUnderStat)
            {
                double raw = 1.0 - (maxRatio * config.PenaltySlope);
                if (raw > config.UnderStatMaxCap) raw = config.UnderStatMaxCap;
                if (raw <= config.MinEffectFloor) { cap = config.MinEffectFloor; hint = "hint.gear.under_stat_floor"; }
                else { cap = raw; hint = "hint.gear.under_stat_capped"; }
            }

            double scaled = Math.Floor(((double)basePower * cap) + 1e-9);
            result.AllowEquip = true;
            result.IsUnderStat = isUnderStat;
            result.EffectCap = cap;
            result.EffectivePower = scaled >= basePower ? basePower : (scaled < 0.0 ? 0 : (int)scaled);
            result.MaxDeficit = maxDeficit > int.MaxValue ? int.MaxValue : (int)maxDeficit;
            result.HintKey = hint;
            result.Error = GearEvalError.None;
            return true;
        }
    }

    public sealed class GearEquipState
    {
        public string EquippedItemKey { get; private set; }
        public GearEvalResult CurrentResult { get; private set; }

        public bool TryEquip(string itemKey, int[] playerStats, int[] requiredStats, int basePower,
            GearPenaltyConfig config, out GearEvalResult result)
        {
            if (string.IsNullOrWhiteSpace(itemKey))
            {
                result = new GearEvalResult { HintKey = "hint.gear.invalid_input", Error = GearEvalError.InvalidItemKey };
                return false;
            }
            GearEvalResult evaluated;
            if (!GearPenaltyEvaluator.TryEvaluate(playerStats, requiredStats, basePower, config, out evaluated))
            {
                result = evaluated;
                return false;
            }
            EquippedItemKey = itemKey;
            CurrentResult = evaluated;
            result = evaluated;
            return true;
        }
    }
}
