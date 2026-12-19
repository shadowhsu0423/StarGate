using System;

namespace StarGate.Proposals.G046
{
    public enum ThermalBand { Freezing, Cold, Comfortable, Hot, Overheating }

    public struct ThermalConfig
    {
        public float ComfortMinC, ComfortMaxC, ShelterTargetC, ShelterBlend;
        public float ExposureRatePerDegSec, RecoveryRatePerSec, MaxExposure;
        public static ThermalConfig CreateDefault()
        {
            ThermalConfig c;
            c.ComfortMinC = 10f; c.ComfortMaxC = 30f;
            c.ShelterTargetC = 20f; c.ShelterBlend = 0.9f;
            c.ExposureRatePerDegSec = 0.5f; c.RecoveryRatePerSec = 5f;
            c.MaxExposure = 100f;
            return c;
        }
    }

    public struct ThermalInput
    {
        public long TickId;
        public float DeltaSeconds, AmbientTempC, ColdInsulationC, HeatInsulationC;
        public bool InShelter;
    }

    public struct ThermalState
    {
        public float Exposure;
        public bool InShelter;
        public long LastTickId;
        public ThermalBand Band;
        public static ThermalState CreateInitial()
        {
            ThermalState s;
            s.Exposure = 0f; s.InShelter = false; s.LastTickId = 0L;
            s.Band = ThermalBand.Comfortable;
            return s;
        }
    }

    public static class HeatExposure
    {
        public static bool TryStep(ThermalState current, ThermalInput input, ThermalConfig config,
            out ThermalState nextState, out string error)
        {
            nextState = current;
            if (!IsValidConfig(config)) { error = "err.invalid_config"; return false; }
            if (!IsFinite(current.Exposure)) { error = "err.invalid_state"; return false; }
            if (!IsFinite(input.DeltaSeconds) || input.DeltaSeconds < 0f ||
                !IsFinite(input.AmbientTempC) ||
                !IsFinite(input.ColdInsulationC) || input.ColdInsulationC < 0f ||
                !IsFinite(input.HeatInsulationC) || input.HeatInsulationC < 0f)
            {
                error = "err.invalid_input";
                return false;
            }
            if (input.TickId < current.LastTickId) { error = "err.stale_tick"; return false; }
            if (input.TickId == current.LastTickId) { error = string.Empty; return true; }
            double effTemp = input.InShelter
                ? (double)input.AmbientTempC + ((double)config.ShelterTargetC - input.AmbientTempC) * config.ShelterBlend
                : (double)input.AmbientTempC;
            double low = (double)config.ComfortMinC - input.ColdInsulationC;
            double high = (double)config.ComfortMaxC + input.HeatInsulationC;
            double cur = (double)current.Exposure;
            double next = cur;
            if (effTemp < low)
                next = cur - (low - effTemp) * config.ExposureRatePerDegSec * input.DeltaSeconds;
            else if (effTemp > high)
                next = cur + (effTemp - high) * config.ExposureRatePerDegSec * input.DeltaSeconds;
            else if (cur != 0.0)
            {
                double rec = (double)config.RecoveryRatePerSec * input.DeltaSeconds;
                next = Math.Abs(cur) <= rec ? 0.0 : (cur > 0.0 ? cur - rec : cur + rec);
            }
            if (double.IsNaN(next)) { error = "err.overflow"; return false; }
            double max = config.MaxExposure;
            if (next > max) next = max;
            if (next < -max) next = -max;
            ThermalState updated;
            updated.Exposure = (float)next;
            updated.InShelter = input.InShelter;
            updated.LastTickId = input.TickId;
            updated.Band = Classify(updated.Exposure, config.MaxExposure);
            nextState = updated;
            error = string.Empty;
            return true;
        }

        public static ThermalBand Classify(float exposure, float maxExposure)
        {
            if (exposure <= -maxExposure) return ThermalBand.Freezing;
            if (exposure < 0f) return ThermalBand.Cold;
            if (exposure >= maxExposure) return ThermalBand.Overheating;
            if (exposure > 0f) return ThermalBand.Hot;
            return ThermalBand.Comfortable;
        }

        private static bool IsValidConfig(ThermalConfig c)
        {
            return IsFinite(c.ComfortMinC) && IsFinite(c.ComfortMaxC) && c.ComfortMinC <= c.ComfortMaxC &&
                IsFinite(c.ShelterTargetC) && IsFinite(c.ShelterBlend) && c.ShelterBlend >= 0f && c.ShelterBlend <= 1f &&
                IsFinite(c.ExposureRatePerDegSec) && c.ExposureRatePerDegSec >= 0f &&
                IsFinite(c.RecoveryRatePerSec) && c.RecoveryRatePerSec >= 0f &&
                IsFinite(c.MaxExposure) && c.MaxExposure > 0f;
        }

        private static bool IsFinite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }
    }
}
