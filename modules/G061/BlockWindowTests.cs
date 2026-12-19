using System;

namespace StarGate.Proposals.G061
{
    public static class BlockWindowTests
    {
        private static int _failed;

        private static void Check(bool cond, string name)
        {
            if (!cond) { _failed++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            BlockConfig cfg = new BlockConfig(150, 1000, 300, 0.6, 0.0, 0.25);
            BlockState s0 = default(BlockState);

            BlockResult r1 = BlockWindowEvaluator.BeginGuard(s0, cfg, 100, 1);
            Check(r1.NextState.Phase == BlockPhase.Active && r1.Error == null, "begin_ok");
            BlockResult rDupSeq = BlockWindowEvaluator.BeginGuard(r1.NextState, cfg, 120, 1);
            Check(rDupSeq.Outcome == BlockOutcome.InvalidInput && rDupSeq.NextState.Equals(r1.NextState), "dup_seq_no_write");
            BlockResult rRep = BlockWindowEvaluator.BeginGuard(r1.NextState, cfg, 180, 2);
            Check(rRep.NextState.Phase == BlockPhase.Active && rRep.NextState.PhaseStartMs == 100, "repeat_no_parry_refresh");
            BlockResult rParry = BlockWindowEvaluator.ResolveHit(rRep.NextState, cfg, 250, 0, 1, 4, 3, 100.0);
            Check(rParry.Outcome == BlockOutcome.Parried && rParry.DamageTaken == 0.0 && rParry.NextState.Phase == BlockPhase.Idle, "parry_boundary");

            BlockResult g2 = BlockWindowEvaluator.BeginGuard(rParry.NextState, cfg, 300, 3);
            BlockResult rBlk = BlockWindowEvaluator.ResolveHit(g2.NextState, cfg, 451, 0, 1, 0, 1, 80.0);
            Check(rBlk.Outcome == BlockOutcome.Blocked && Math.Abs(rBlk.DamageTaken - 20.0) < 1e-9, "block_after_parry");
            BlockResult rBack = BlockWindowEvaluator.ResolveHit(rBlk.NextState, cfg, 500, 0, 1, 0, -1, 80.0);
            Check(rBack.Outcome == BlockOutcome.BypassedAngle && rBack.DamageTaken == 80.0, "angle_bypass");

            BlockResult eZero = BlockWindowEvaluator.ResolveHit(rBack.NextState, cfg, 510, 0, 0, 0, 1, 50.0);
            BlockResult eInf = BlockWindowEvaluator.ResolveHit(rBack.NextState, cfg, 510, 1e200, 0, 0, 1, 50.0);
            BlockResult eBack = BlockWindowEvaluator.ResolveHit(rBack.NextState, cfg, 400, 0, 1, 0, 1, 50.0);
            BlockResult eCfg = BlockWindowEvaluator.ResolveHit(rBack.NextState, new BlockConfig(0, 100, 0, 0.5, 0, 0), 510, 0, 1, 0, 1, 50.0);
            Check(eZero.Outcome == BlockOutcome.InvalidInput && eZero.NextState.Equals(rBack.NextState)
                && eInf.Outcome == BlockOutcome.InvalidInput && eInf.NextState.Equals(rBack.NextState)
                && eBack.Outcome == BlockOutcome.InvalidInput && eBack.NextState.Equals(rBack.NextState)
                && eCfg.Outcome == BlockOutcome.InvalidInput && eCfg.NextState.Equals(rBack.NextState), "error_no_partial_write");
            BlockResult rRec = BlockWindowEvaluator.ResolveHit(eZero.NextState, cfg, 520, 0, 1, 0, 1, 40.0);
            Check(rRec.Outcome == BlockOutcome.Blocked && Math.Abs(rRec.DamageTaken - 10.0) < 1e-9, "error_recovery");

            BlockResult rExp = BlockWindowEvaluator.ResolveHit(rRec.NextState, cfg, 1301, 0, 1, 0, 1, 50.0);
            Check(rExp.Outcome == BlockOutcome.BypassedNotActive && rExp.NextState.Phase == BlockPhase.Cooldown, "max_hold_expiry");
            BlockResult rCd = BlockWindowEvaluator.BeginGuard(rExp.NextState, cfg, 1500, 4);
            Check(rCd.NextState.Phase == BlockPhase.Cooldown, "cooldown_blocks_guard");
            BlockResult rReady = BlockWindowEvaluator.BeginGuard(rCd.NextState, cfg, 1600, 5);
            Check(rReady.NextState.Phase == BlockPhase.Active && rReady.NextState.PhaseStartMs == 1600, "cooldown_recovered");
            BlockResult rEnd = BlockWindowEvaluator.EndGuard(rReady.NextState, cfg, 1650, 6);
            Check(rEnd.NextState.Phase == BlockPhase.Cooldown && rEnd.NextState.PhaseStartMs == 1650, "end_guard_cooldown");
            BlockState nearMax = new BlockState(BlockPhase.Active, long.MaxValue - 100, long.MaxValue - 100, 10);
            BlockResult rMax = BlockWindowEvaluator.ResolveHit(nearMax, cfg, long.MaxValue, 0, 1, 0, 1, 50.0);
            Check(rMax.Outcome == BlockOutcome.Parried && rMax.DamageTaken == 0.0, "long_max_no_overflow");

            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
