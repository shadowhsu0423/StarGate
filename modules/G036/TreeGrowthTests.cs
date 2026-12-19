using System;

namespace StarGate.Proposals.G036
{
    public static class TreeGrowthTests
    {
        private static int _failed;
        private static void Check(bool ok, string name) { if (!ok) { _failed++; Console.WriteLine("FAIL: " + name); } }
        private static bool Same(TreeState a, TreeState b) { return a.Status == b.Status && a.Stage == b.Stage && a.Progress == b.Progress && a.LastTickId == b.LastTickId; }

        public static int Main()
        {
            TreeConfig cfg = new TreeConfig(8, 6, 2, 10, 3, 4);
            TreeEnv good = new TreeEnv(true, 8, 6, 2);
            // Normal lifecycle & regeneration
            TreeResult r = TreeGrowth.TryPlant(cfg, good, 1L);
            Check(r.Error == TreeError.None && r.State.Status == TreeStatus.Growing, "plant_ok");
            r = TreeGrowth.Step(r.State, cfg, good, 15, 2L);
            Check(r.Error == TreeError.None && r.State.Stage == 1 && r.State.Progress == 15L, "grow_stage1");
            TreeResult mat = TreeGrowth.Step(r.State, cfg, good, 20, 3L);
            Check(mat.State.Status == TreeStatus.Mature && mat.State.Stage == 3 && mat.State.Progress == 30L, "mature_clamp");
            TreeResult harv = TreeGrowth.Harvest(mat.State, cfg, 4L);
            Check(harv.Error == TreeError.None && harv.Yield == 4 && harv.State.Status == TreeStatus.Growing && harv.State.Progress == 0L, "harvest_regrow");
            // Light/space boundaries & recovery
            TreeResult lowLight = TreeGrowth.Step(r.State, cfg, new TreeEnv(true, 7, 6, 2), 10, 3L);
            TreeResult lowHead = TreeGrowth.Step(lowLight.State, cfg, new TreeEnv(true, 8, 5, 2), 10, 4L);
            TreeResult lowCanopy = TreeGrowth.Step(lowHead.State, cfg, new TreeEnv(true, 8, 6, 1), 10, 5L);
            Check(lowLight.State.Status == TreeStatus.Stalled && lowHead.State.Status == TreeStatus.Stalled
                && lowCanopy.State.Status == TreeStatus.Stalled && lowCanopy.State.Progress == 15L, "stall_light_space");
            TreeResult rec = TreeGrowth.Step(lowCanopy.State, cfg, good, 5, 6L);
            Check(rec.State.Status == TreeStatus.Growing && rec.State.Stage == 2 && rec.State.Progress == 20L, "recover_grow");
            // Ground dug out (plant, growing, repeat, mature)
            Check(TreeGrowth.TryPlant(cfg, new TreeEnv(false, 8, 6, 2), 1L).Error == TreeError.NoGround, "plant_no_ground");
            TreeResult up = TreeGrowth.Step(r.State, cfg, new TreeEnv(false, 8, 6, 2), 5, 3L);
            Check(up.State.Status == TreeStatus.Uprooted && up.UprootedNow && up.State.Progress == 15L, "uproot_growing");
            TreeResult up2 = TreeGrowth.Step(up.State, cfg, good, 5, 4L);
            Check(up2.State.Status == TreeStatus.Uprooted && !up2.UprootedNow, "uproot_stays_idempotent");
            TreeResult upMat = TreeGrowth.Step(mat.State, cfg, new TreeEnv(false, 8, 6, 2), 5, 4L);
            Check(upMat.State.Status == TreeStatus.Uprooted && upMat.UprootedNow, "uproot_mature");
            // Duplicate, invalid & no partial write
            TreeResult dup = TreeGrowth.Step(r.State, cfg, good, 5, 2L);
            Check(dup.Error == TreeError.DuplicateTick && Same(dup.State, r.State), "dup_step");
            TreeResult badTick = TreeGrowth.Step(r.State, cfg, good, 5, 1L);
            Check(badTick.Error == TreeError.InvalidTick && Same(badTick.State, r.State), "back_tick");
            TreeResult badCfg = TreeGrowth.Step(r.State, new TreeConfig(8, 6, 2, 0, 3, 4), good, 5, 3L);
            TreeResult badDelta = TreeGrowth.Step(r.State, cfg, good, 0, 3L);
            TreeResult badEnv = TreeGrowth.Step(r.State, cfg, new TreeEnv(true, -1, 6, 2), 5, 3L);
            Check(badCfg.Error == TreeError.InvalidConfig && Same(badCfg.State, r.State)
                && badDelta.Error == TreeError.InvalidInput && Same(badDelta.State, r.State)
                && badEnv.Error == TreeError.InvalidInput && Same(badEnv.State, r.State), "no_partial_write");
            TreeResult earlyH = TreeGrowth.Harvest(r.State, cfg, 3L);
            TreeResult dupH = TreeGrowth.Harvest(harv.State, cfg, 4L);
            Check(earlyH.Error == TreeError.NotMature && earlyH.Yield == 0 && Same(earlyH.State, r.State)
                && dupH.Error == TreeError.DuplicateTick && dupH.Yield == 0 && Same(dupH.State, harv.State), "harvest_guards");
            // Overflow boundary
            TreeConfig huge = new TreeConfig(0, 0, 0, int.MaxValue, int.MaxValue, 1);
            long cap = (long)int.MaxValue * (long)int.MaxValue;
            TreeState nearCap = new TreeState(TreeStatus.Growing, int.MaxValue - 1, cap - 5L, 1L);
            TreeResult ov = TreeGrowth.Step(nearCap, huge, good, int.MaxValue, 2L);
            Check(ov.Error == TreeError.None && ov.State.Status == TreeStatus.Mature
                && ov.State.Stage == int.MaxValue && ov.State.Progress == cap, "overflow_safe");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
