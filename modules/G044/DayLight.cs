using System;

namespace StarGate.Proposals.G044
{
    public enum DayPhase { Night = 0, Dawn = 1, Day = 2, Dusk = 3 }

    public sealed class DayLightConfig
    {
        public double DayLengthSeconds { get; private set; }
        public double DawnStart { get; private set; }
        public double DayStart { get; private set; }
        public double DuskStart { get; private set; }
        public double NightStart { get; private set; }
        public double MinIntensity { get; private set; }
        public double MaxIntensity { get; private set; }
        private DayLightConfig() { }

        public static bool TryCreate(
            double dayLengthSeconds, double dawnStart, double dayStart, double duskStart,
            double nightStart, double minIntensity, double maxIntensity,
            out DayLightConfig config, out string error)
        {
            config = null;
            if (!IsFinite(dayLengthSeconds) || dayLengthSeconds <= 0.0) { error = "invalid_day_length"; return false; }
            if (!IsFinite(dawnStart) || !IsFinite(dayStart) || !IsFinite(duskStart) || !IsFinite(nightStart)
                || dawnStart < 0.0 || dawnStart >= dayStart || dayStart >= duskStart || duskStart >= nightStart || nightStart > 1.0)
            { error = "invalid_phase_bounds"; return false; }
            if (!IsFinite(minIntensity) || !IsFinite(maxIntensity) || minIntensity < 0.0 || minIntensity > maxIntensity)
            { error = "invalid_intensity"; return false; }
            config = new DayLightConfig
            {
                DayLengthSeconds = dayLengthSeconds, DawnStart = dawnStart, DayStart = dayStart,
                DuskStart = duskStart, NightStart = nightStart, MinIntensity = minIntensity, MaxIntensity = maxIntensity
            };
            error = string.Empty; return true;
        }
        internal static bool IsFinite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    public struct DayLightSample
    {
        public long DayIndex;
        public double NormalizedTime;
        public DayPhase Phase;
        public double Intensity;
        public double SunElevation;
    }

    public sealed class DayLightMachine
    {
        private const double MaxSafeDays = 9223372036854774784.0;
        private readonly DayLightConfig _config;
        private long _dayIndex;
        private double _elapsedSeconds;

        public DayLightMachine(DayLightConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
        }

        public long DayIndex { get { return _dayIndex; } }
        public double ElapsedSeconds { get { return _elapsedSeconds; } }

        public bool TrySetTime(long dayIndex, double elapsedSeconds, out string error)
        {
            if (dayIndex < 0) { error = "negative_day"; return false; }
            if (!DayLightConfig.IsFinite(elapsedSeconds) || elapsedSeconds < 0.0 || elapsedSeconds >= _config.DayLengthSeconds)
            { error = "invalid_elapsed"; return false; }
            _dayIndex = dayIndex; _elapsedSeconds = elapsedSeconds; error = string.Empty; return true;
        }

        public bool TryAdvance(double deltaSeconds, out string error)
        {
            if (!DayLightConfig.IsFinite(deltaSeconds) || deltaSeconds < 0.0) { error = "invalid_delta"; return false; }
            if (deltaSeconds == 0.0) { error = string.Empty; return true; }
            double len = _config.DayLengthSeconds;
            double q = Math.Floor(deltaSeconds / len);
            if (!DayLightConfig.IsFinite(q) || q > MaxSafeDays) { error = "day_overflow"; return false; }
            long addDays = (long)q;
            double rem = deltaSeconds - (q * len);
            if (rem < 0.0) rem = 0.0;
            else if (rem >= len) { addDays += 1; rem = 0.0; }
            double nextElapsed = _elapsedSeconds + rem;
            if (nextElapsed >= len) { addDays += 1; nextElapsed -= len; if (nextElapsed >= len || nextElapsed < 0.0) nextElapsed = 0.0; }
            if (addDays > long.MaxValue - _dayIndex) { error = "day_overflow"; return false; }
            _dayIndex += addDays; _elapsedSeconds = nextElapsed; error = string.Empty; return true;
        }

        public DayLightSample Sample() { DayLightSample s; string err; TryEvaluate(_config, _dayIndex, _elapsedSeconds, out s, out err); return s; }

        public static bool TryEvaluate(DayLightConfig config, long dayIndex, double elapsedSeconds, out DayLightSample sample, out string error)
        {
            sample = new DayLightSample();
            if (config == null || dayIndex < 0 || !DayLightConfig.IsFinite(elapsedSeconds)
                || elapsedSeconds < 0.0 || elapsedSeconds >= config.DayLengthSeconds) { error = "invalid_state"; return false; }
            double t = elapsedSeconds / config.DayLengthSeconds;
            if (t >= 1.0) t = 0.0;
            DayPhase phase; double f;
            if (t < config.DawnStart || t >= config.NightStart) { phase = DayPhase.Night; f = 0.0; }
            else if (t < config.DayStart) { phase = DayPhase.Dawn; f = (t - config.DawnStart) / (config.DayStart - config.DawnStart); }
            else if (t < config.DuskStart) { phase = DayPhase.Day; f = 1.0; }
            else { phase = DayPhase.Dusk; f = 1.0 - (t - config.DuskStart) / (config.NightStart - config.DuskStart); }
            sample.DayIndex = dayIndex; sample.NormalizedTime = t; sample.Phase = phase;
            sample.Intensity = config.MinIntensity + (config.MaxIntensity - config.MinIntensity) * f;
            sample.SunElevation = -Math.Cos(2.0 * Math.PI * t); error = string.Empty; return true;
        }

        public static bool TryIsInWindow(double normalizedTime, double start, double end, out bool inside)
        {
            inside = false;
            if (!DayLightConfig.IsFinite(normalizedTime) || !DayLightConfig.IsFinite(start) || !DayLightConfig.IsFinite(end)
                || normalizedTime < 0.0 || normalizedTime >= 1.0 || start < 0.0 || start >= 1.0 || end < 0.0 || end >= 1.0)
                return false;
            inside = start < end ? (normalizedTime >= start && normalizedTime < end)
                : (start > end && (normalizedTime >= start || normalizedTime < end));
            return true;
        }
    }
}
