using System;

namespace StarGate.Proposals.G033
{
    public struct BiomeConfig
    {
        public double SeaLevel, AlpineAltitude, LapseRatePerCell, BlendWidth;
        public double ColdThreshold, DryThreshold, WetThreshold;
        public static BiomeConfig CreateDefault()
        {
            BiomeConfig c = new BiomeConfig();
            c.SeaLevel = 0.0; c.AlpineAltitude = 96.0; c.LapseRatePerCell = 0.004;
            c.BlendWidth = 0.16; c.ColdThreshold = 0.30; c.DryThreshold = 0.32; c.WetThreshold = 0.68;
            return c;
        }
    }

    public struct ClimateSample
    {
        public double Temperature, Moisture, Altitude;
        public ClimateSample(double temperature, double moisture, double altitude)
        {
            Temperature = temperature; Moisture = moisture; Altitude = altitude;
        }
    }

    public struct BiomeBlendResult
    {
        public string PrimaryKey, SecondaryKey;
        public double PrimaryWeight, SecondaryWeight, EffectiveTemperature;
        public bool IsTransition;
    }

    public static class BiomeBlend
    {
        public const int ChunkSize = 32;
        public const double MaxAbsAltitude = 1000000.0;
        private static readonly string[] Keys = new string[]
        {
            "biome.ocean", "biome.alpine", "biome.tundra",
            "biome.desert", "biome.forest", "biome.rainforest"
        };

        public static bool TryEvaluate(
            BiomeConfig config, ClimateSample sample, out BiomeBlendResult result, out string error)
        {
            result = default(BiomeBlendResult);
            if (!ValidateConfig(config, out error) || !ValidateSample(sample, out error)) { return false; }
            double elev = sample.Altitude > config.SeaLevel ? sample.Altitude - config.SeaLevel : 0.0;
            double effTemp = Clamp01(sample.Temperature - elev * config.LapseRatePerCell);
            double altNorm = (sample.Altitude - config.SeaLevel) / (config.AlpineAltitude - config.SeaLevel);
            double hw = config.BlendWidth * 0.5;
            double ocean = 1.0 - SmoothStep(0.0, config.BlendWidth, altNorm);
            double alpine = SmoothStep(1.0 - config.BlendWidth, 1.0, altNorm);
            double land = Clamp01(1.0 - ocean - alpine);
            double sCold = SmoothStep(config.ColdThreshold - hw, config.ColdThreshold + hw, effTemp);
            double sDry = SmoothStep(config.DryThreshold - hw, config.DryThreshold + hw, sample.Moisture);
            double sWet = SmoothStep(config.WetThreshold - hw, config.WetThreshold + hw, sample.Moisture);
            double[] w = new double[]
            {
                ocean, alpine, land * (1.0 - sCold),
                land * sCold * (1.0 - sDry), land * sCold * (sDry - sWet), land * sCold * sWet
            };
            int p = w[1] > w[0] ? 1 : 0, s = p == 0 ? 1 : 0;
            for (int i = 2; i < w.Length; i++)
            {
                if (w[i] > w[p]) { s = p; p = i; } else if (w[i] > w[s]) { s = i; }
            }
            double total = w[p] + w[s];
            double pw = total > 0.0 ? w[p] / total : 1.0, sw = total > 0.0 ? w[s] / total : 0.0;
            bool trans = sw > 1e-6;
            BiomeBlendResult built = new BiomeBlendResult();
            built.PrimaryKey = Keys[p]; built.SecondaryKey = trans ? Keys[s] : Keys[p];
            built.PrimaryWeight = trans ? pw : 1.0; built.SecondaryWeight = trans ? sw : 0.0;
            built.EffectiveTemperature = effTemp; built.IsTransition = trans;
            result = built; error = string.Empty;
            return true;
        }

        public static bool TryEvaluateBatch(
            BiomeConfig config, ClimateSample[] samples, BiomeBlendResult[] destination, out string error)
        {
            if (!ValidateConfig(config, out error)) { return false; }
            if (samples == null || destination == null || destination.Length < samples.Length) { error = "invalid.buffer"; return false; }
            BiomeBlendResult[] staging = new BiomeBlendResult[samples.Length];
            for (int i = 0; i < samples.Length; i++) { if (!TryEvaluate(config, samples[i], out staging[i], out error)) { return false; } }
            Array.Copy(staging, 0, destination, 0, samples.Length);
            error = string.Empty; return true;
        }

        private static bool ValidateConfig(BiomeConfig c, out string error)
        {
            if (!IsFinite(c.SeaLevel) || !IsFinite(c.AlpineAltitude) || !IsFinite(c.LapseRatePerCell) ||
                !IsFinite(c.BlendWidth) || !IsFinite(c.ColdThreshold) || !IsFinite(c.DryThreshold) ||
                !IsFinite(c.WetThreshold) || Math.Abs(c.SeaLevel) > MaxAbsAltitude ||
                Math.Abs(c.AlpineAltitude) > MaxAbsAltitude || (c.AlpineAltitude - c.SeaLevel) < 1.0 ||
                c.LapseRatePerCell < 0.0 || c.LapseRatePerCell > 1.0 || c.BlendWidth < 1e-4 ||
                c.BlendWidth > 0.5 || c.ColdThreshold <= 0.0 || c.ColdThreshold >= 1.0 ||
                c.DryThreshold <= 0.0 || c.DryThreshold >= c.WetThreshold || c.WetThreshold >= 1.0)
            { error = "invalid.config"; return false; }
            error = string.Empty; return true;
        }

        private static bool ValidateSample(ClimateSample s, out string error)
        {
            if (!IsFinite(s.Temperature) || !IsFinite(s.Moisture) || !IsFinite(s.Altitude) ||
                s.Temperature < 0.0 || s.Temperature > 1.0 || s.Moisture < 0.0 || s.Moisture > 1.0 ||
                Math.Abs(s.Altitude) > MaxAbsAltitude)
            { error = "invalid.sample"; return false; }
            error = string.Empty; return true;
        }

        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        private static double Clamp01(double v) { return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v); }
        private static double SmoothStep(double e0, double e1, double x)
        {
            double t = Clamp01((x - e0) / (e1 - e0)); return t * t * (3.0 - 2.0 * t);
        }
    }
}
