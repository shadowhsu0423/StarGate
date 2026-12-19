using System;

namespace StarGate.Proposals.G033
{
    public static class BiomeBlendTests
    {
        private static int failures;
        private static void Check(bool cond, string name) { if (!cond) { failures++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            BiomeConfig cfg = BiomeConfig.CreateDefault();
            BiomeBlendResult r, r2;
            string err;
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.6, 0.5, -5.0), out r, out err) && r.PrimaryKey == "biome.ocean" && !r.IsTransition, "normal.ocean");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.5, 96.0), out r, out err) && r.PrimaryKey == "biome.alpine" && !r.IsTransition, "normal.alpine");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.1, 32.0), out r, out err) && r.PrimaryKey == "biome.desert" && !r.IsTransition, "normal.desert");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.5, 32.0), out r, out err) && r.PrimaryKey == "biome.forest" && !r.IsTransition, "normal.forest");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.9, 32.0), out r, out err) && r.PrimaryKey == "biome.rainforest" && !r.IsTransition, "normal.rainforest");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.4, 0.5, 64.0), out r, out err) && r.PrimaryKey == "biome.tundra" && Math.Abs(r.EffectiveTemperature - 0.144) < 1e-9, "lapse.tundra");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.30, 32.0), out r, out err) && r.IsTransition && r.PrimaryKey == "biome.desert" && r.SecondaryKey == "biome.forest" && r.PrimaryWeight > 0.5 && r.SecondaryWeight > 0.0 && Math.Abs(r.PrimaryWeight + r.SecondaryWeight - 1.0) < 1e-9, "blend.moisture");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.8, 0.5, 6.0), out r, out err) && r.IsTransition && r.PrimaryKey == "biome.ocean" && r.SecondaryKey == "biome.forest" && r.PrimaryWeight > 0.5 && r.SecondaryWeight > 0.0, "blend.altitude");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.40, 0.5, 32.0), out r, out err) && r.IsTransition && r.PrimaryKey == "biome.tundra" && r.SecondaryKey == "biome.forest" && r.PrimaryWeight > 0.5 && r.SecondaryWeight > 0.0, "blend.temperature");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(1.0, 0.0, 1000000.0), out r, out err) && r.PrimaryKey == "biome.alpine" && r.EffectiveTemperature == 0.0, "bound.maxAlt");
            Check(BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.0, 1.0, -1000000.0), out r, out err) && r.PrimaryKey == "biome.ocean", "bound.minAlt");
            Check(!BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.5, 0.5, double.MaxValue), out r, out err) && err == "invalid.sample" && r.PrimaryKey == null, "overflow.alt");
            Check(!BiomeBlend.TryEvaluate(cfg, new ClimateSample(double.NaN, 0.5, 0.0), out r, out err) && !BiomeBlend.TryEvaluate(cfg, new ClimateSample(0.5, 1.01, 0.0), out r, out err), "invalid.sample");
            BiomeConfig badCfg = cfg; badCfg.BlendWidth = 0.0;
            Check(!BiomeBlend.TryEvaluate(badCfg, new ClimateSample(0.5, 0.5, 10.0), out r, out err) && err == "invalid.config", "invalid.config");
            BiomeBlendResult[] dst = new BiomeBlendResult[2]; dst[0].PrimaryKey = "biome.sentinel";
            ClimateSample[] batch = new ClimateSample[] { new ClimateSample(0.8, 0.5, 32.0), new ClimateSample(0.5, double.PositiveInfinity, 32.0) };
            Check(!BiomeBlend.TryEvaluateBatch(cfg, batch, dst, out err) && dst[0].PrimaryKey == "biome.sentinel", "batch.noPartialWrite");
            batch[1] = new ClimateSample(0.8, 0.1, 32.0);
            Check(BiomeBlend.TryEvaluateBatch(cfg, batch, dst, out err) && dst[0].PrimaryKey == "biome.forest" && dst[1].PrimaryKey == "biome.desert", "batch.recover");
            ClimateSample rep = new ClimateSample(0.40, 0.30, 6.0);
            Check(BiomeBlend.TryEvaluate(cfg, rep, out r, out err) && BiomeBlend.TryEvaluate(cfg, rep, out r2, out err) && r.PrimaryKey == r2.PrimaryKey && r.SecondaryKey == r2.SecondaryKey && r.PrimaryWeight == r2.PrimaryWeight && r.EffectiveTemperature == r2.EffectiveTemperature, "repeat.idempotent");
            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES=" + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
