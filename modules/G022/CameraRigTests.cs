using System;

namespace StarGate.Proposals.G022
{
    public static class CameraRigTests
    {
        public static int Main()
        {
            int fails = 0;
            CameraRigConfig cfg = new CameraRigConfig { MinDistance = 0.5f, MaxDistance = 12f, CollisionPadding = 0.4f, PullInSpeed = 0f, RecoverSpeed = 4f, RecoverDelay = 0.25f };
            CameraRigState s;
            string err;
            if (!Check(CameraRig.TryCreateState(6f, cfg, out s, out err) && Near(s.CurrentDistance, 6f), "init")) fails++;

            // Occlusion instant pull-in and smooth delayed recovery
            CameraRigInput occ = new CameraRigInput { Mode = CameraViewMode.ThirdPerson, DesiredDistance = 6f, HasOcclusion = true, HitDistance = 2.4f, DeltaTime = 0.05f };
            if (!Check(CameraRig.TryStep(s, occ, cfg, out s, out err) && Near(s.CurrentDistance, 2f) && s.IsOccluded, "pull_in_snap")) fails++;

            CameraRigInput clr = new CameraRigInput { Mode = CameraViewMode.ThirdPerson, DesiredDistance = 6f, HasOcclusion = false, HitDistance = 0f, DeltaTime = 0.2f };
            if (!Check(CameraRig.TryStep(s, clr, cfg, out s, out err) && Near(s.CurrentDistance, 2f) && !s.IsOccluded, "recover_wait")) fails++;
            if (!Check(CameraRig.TryStep(s, clr, cfg, out s, out err) && Near(s.CurrentDistance, 2.6f), "recover_smooth")) fails++;

            // Repeated input converges cleanly without overshoot
            for (int i = 0; i < 20; i++)
                if (!Check(CameraRig.TryStep(s, clr, cfg, out s, out err), "repeat_step")) fails++;
            if (!Check(Near(s.CurrentDistance, 6f) && Near(s.RecoverTimer, 0.25f), "repeat_settle")) fails++;

            // Rate-limited pull-in and dt == 0 boundary
            CameraRigConfig rateCfg = cfg; rateCfg.PullInSpeed = 10f;
            CameraRigInput zeroDt = occ; zeroDt.DeltaTime = 0f;
            if (!Check(CameraRig.TryStep(s, zeroDt, rateCfg, out s, out err) && Near(s.CurrentDistance, 6f), "zero_dt")) fails++;
            if (!Check(CameraRig.TryStep(s, occ, rateCfg, out s, out err) && Near(s.CurrentDistance, 5.5f), "pull_in_rate")) fails++;

            // Boundary: hit < padding clamps to MinDistance; FirstPerson forces MinDistance
            CameraRigInput closeHit = occ; closeHit.HitDistance = 0.1f;
            if (!Check(CameraRig.TryStep(s, closeHit, cfg, out s, out err) && Near(s.CurrentDistance, 0.5f), "clamp_min")) fails++;
            CameraRigInput fp = occ; fp.Mode = CameraViewMode.FirstPerson;
            if (!Check(CameraRig.TryStep(s, fp, cfg, out s, out err) && Near(s.CurrentDistance, 0.5f) && !s.IsOccluded, "first_person")) fails++;

            // Overflow guard: huge dt and speed stay finite
            CameraRigConfig hugeCfg = cfg; hugeCfg.RecoverSpeed = float.MaxValue;
            CameraRigInput hugeDt = clr; hugeDt.DeltaTime = float.MaxValue;
            CameraRigState hugeNext;
            if (!Check(CameraRig.TryStep(s, hugeDt, hugeCfg, out hugeNext, out err) && Near(hugeNext.CurrentDistance, 6f), "overflow_guard")) fails++;

            // Error recovery: invalid input/config must not partially write state
            CameraRigState before = s;
            CameraRigInput bad = occ; bad.HitDistance = float.NaN;
            CameraRigState afterBad;
            bool okBad = CameraRig.TryStep(before, bad, cfg, out afterBad, out err);
            if (!Check(!okBad && err == "invalid_hit_distance" && afterBad.CurrentDistance == before.CurrentDistance && afterBad.RecoverTimer == before.RecoverTimer && afterBad.IsOccluded == before.IsOccluded, "bad_no_partial_write")) fails++;
            CameraRigConfig badCfg = cfg; badCfg.MinDistance = 20f;
            if (!Check(!CameraRig.TryStep(before, clr, badCfg, out afterBad, out err) && afterBad.CurrentDistance == before.CurrentDistance, "bad_cfg_no_write")) fails++;
            if (!Check(CameraRig.TryStep(afterBad, clr, cfg, out s, out err) && Near(s.CurrentDistance, 0.5f), "recover_after_error")) fails++;

            Console.WriteLine(fails == 0 ? "PASS" : "FAIL:" + fails);
            return fails == 0 ? 0 : 1;
        }

        private static bool Near(float a, float b) { return Math.Abs(a - b) < 1e-4f; }
        private static bool Check(bool cond, string name) { if (!cond) Console.Error.WriteLine("FAIL " + name); return cond; }
    }
}
