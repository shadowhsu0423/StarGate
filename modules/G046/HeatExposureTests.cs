using System;

namespace StarGate.Proposals.G046
{
    public static class HeatExposureTests
    {
        private static int _failed;

        public static int Main()
        {
            ThermalConfig cfg = ThermalConfig.CreateDefault();
            ThermalState s0 = ThermalState.CreateInitial();
            ThermalState s1, s2, s3, s4, sDup, sBad, sRec, sExt;
            string err;
            Check(HeatExposure.TryStep(s0, Make(1L, 2f, -10f, 0f, 0f, false), cfg, out s1, out err), "cold_ok");
            Check(Near(s1.Exposure, -20f) && s1.Band == ThermalBand.Cold && !s1.InShelter, "cold_val");
            Check(HeatExposure.TryStep(s1, Make(2L, 2f, -10f, 20f, 0f, false), cfg, out s2, out err), "gear_ok");
            Check(Near(s2.Exposure, -10f) && s2.Band == ThermalBand.Cold, "gear_recover");
            Check(HeatExposure.TryStep(s2, Make(3L, 3f, -20f, 0f, 0f, true), cfg, out s3, out err), "shelter_ok");
            Check(Near(s3.Exposure, 0f) && s3.InShelter && s3.Band == ThermalBand.Comfortable, "shelter_recover");
            Check(HeatExposure.TryStep(s3, Make(4L, 2f, 50f, 0f, 10f, false), cfg, out s4, out err), "heat_ok");
            Check(Near(s4.Exposure, 10f) && !s4.InShelter && s4.Band == ThermalBand.Hot, "heat_val");

            Check(HeatExposure.TryStep(s4, Make(4L, 5f, -50f, 0f, 0f, true), cfg, out sDup, out err), "dup_ok");
            Check(Near(sDup.Exposure, 10f) && !sDup.InShelter && sDup.LastTickId == 4L, "dup_noop");
            Check(!HeatExposure.TryStep(s4, Make(3L, 1f, 20f, 0f, 0f, true), cfg, out sBad, out err), "stale_rej");
            Check(err == "err.stale_tick" && Near(sBad.Exposure, 10f) && sBad.LastTickId == 4L, "stale_unchanged");

            Check(!HeatExposure.TryStep(s4, Make(5L, -1f, 20f, 0f, 0f, true), cfg, out sBad, out err), "neg_dt_rej");
            Check(err == "err.invalid_input" && !sBad.InShelter && sBad.LastTickId == 4L, "neg_dt_unchanged");
            Check(!HeatExposure.TryStep(s4, Make(5L, 1f, float.NaN, 0f, 0f, true), cfg, out sBad, out err), "nan_rej");
            ThermalConfig badCfg = cfg; badCfg.ComfortMinC = 40f;
            Check(!HeatExposure.TryStep(s4, Make(5L, 1f, 20f, 0f, 0f, true), badCfg, out sBad, out err), "cfg_rej");
            Check(err == "err.invalid_config" && sBad.LastTickId == 4L, "cfg_unchanged");
            Check(HeatExposure.TryStep(s4, Make(5L, 2f, 20f, 0f, 0f, true), cfg, out sRec, out err), "recover_ok");
            Check(Near(sRec.Exposure, 0f) && sRec.InShelter && sRec.LastTickId == 5L, "recover_val");

            Check(HeatExposure.TryStep(sRec, Make(6L, float.MaxValue, -1e30f, 0f, 0f, false), cfg, out sExt, out err), "freeze_ok");
            Check(Near(sExt.Exposure, -100f) && sExt.Band == ThermalBand.Freezing, "freeze_clamp");
            Check(HeatExposure.TryStep(sExt, Make(7L, float.MaxValue, 1e30f, 0f, 0f, false), cfg, out sExt, out err), "overheat_ok");
            Check(Near(sExt.Exposure, 100f) && sExt.Band == ThermalBand.Overheating, "overheat_clamp");
            Check(HeatExposure.TryStep(sExt, Make(8L, 0f, 20f, 0f, 0f, true), cfg, out sExt, out err), "zero_dt_ok");
            Check(Near(sExt.Exposure, 100f) && sExt.InShelter && sExt.LastTickId == 8L, "zero_dt_val");

            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL:" + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static ThermalInput Make(long tick, float dt, float amb, float cold, float heat, bool shelter)
        {
            ThermalInput i;
            i.TickId = tick; i.DeltaSeconds = dt; i.AmbientTempC = amb;
            i.ColdInsulationC = cold; i.HeatInsulationC = heat; i.InShelter = shelter;
            return i;
        }

        private static bool Near(float a, float b) { return Math.Abs(a - b) < 1e-4f; }
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL " + name); } }
    }
}
