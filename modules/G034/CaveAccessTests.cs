using System;

namespace StarGate.Proposals.G034
{
    public static class CaveAccessTests
    {
        private static int failed;

        private static void Check(bool cond, string name)
        {
            if (!cond) { failed++; Console.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            CaveAccessVerifier v = new CaveAccessVerifier();
            AccessResult r, r2;
            // 1. Uninitialized & overflow boundary
            Check(!v.TryEvaluate(0, 0, 0, out r), "uninit_eval");
            Check(!v.TryLoad(new CaveConfig(int.MaxValue, int.MaxValue, 2, 1), new CaveCell[1]), "overflow_dims");
            // 2. 1x1x1 boundary (start on Exit)
            Check(v.TryLoad(new CaveConfig(1, 1, 1, 0), new CaveCell[] { CaveCell.Exit }), "load_1x1x1");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.DirectExit && r.Steps == 0, "start_on_exit");
            // 3. Normal: breakable wall (y-up 1x3x1) & sealed when budget=0
            CaveCell[] shaft = { CaveCell.Open, CaveCell.Breakable, CaveCell.Exit };
            Check(v.TryLoad(new CaveConfig(1, 3, 1, 0), shaft), "load_budget0");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.Sealed, "sealed_no_budget");
            Check(v.TryLoad(new CaveConfig(1, 3, 1, 1), shaft), "load_budget1");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.BreakableExit && r.BreaksUsed == 1 && r.Steps == 2, "breakable_exit");
            // 4. Duplicate evaluation (idempotent) & duplicate patch indices
            Check(v.TryEvaluate(0, 0, 0, out r2) && r2.Status == r.Status && r2.Steps == r.Steps && r2.ExitIndex == r.ExitIndex, "dup_eval");
            Check(v.TryPatchCells(new int[] { 1, 1 }, new CaveCell[] { CaveCell.Solid, CaveCell.Open }), "dup_patch");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.DirectExit && r.BreaksUsed == 0, "direct_after_patch");
            // 5. No partial write on failed patch / load & error recovery
            Check(!v.TryPatchCells(new int[] { 1, 99 }, new CaveCell[] { CaveCell.Solid, CaveCell.Solid }), "atomic_patch_fail");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.DirectExit, "no_partial_patch");
            Check(!v.TryLoad(new CaveConfig(1, 2, 1, 0), new CaveCell[] { CaveCell.Open, (CaveCell)99 }), "bad_enum_load");
            Check(v.LastResult.Status == AccessStatus.DirectExit && !v.TryEvaluate(0, 9, 0, out r), "keep_state_and_oob");
            Check(v.LastResult.Status == AccessStatus.DirectExit, "oob_keeps_last");
            // 6. Full 32x32x32 chunk boundary & MaxBreaks=int.MaxValue no overflow
            CaveCell[] chunk = new CaveCell[CaveConfig.DefaultMaxVolume];
            chunk[0] = CaveCell.Open; chunk[1] = CaveCell.Breakable; chunk[2] = CaveCell.Exit;
            Check(v.TryLoad(new CaveConfig(32, 32, 32, int.MaxValue), chunk), "load_chunk32");
            Check(v.TryEvaluate(0, 0, 0, out r) && r.Status == AccessStatus.BreakableExit && r.BreaksUsed == 1, "chunk32_eval");
            Console.WriteLine(failed == 0 ? "PASS: G034" : "FAIL: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
