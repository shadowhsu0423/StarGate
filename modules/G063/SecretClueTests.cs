using System;

namespace StarGate.Proposals.G063
{
    public static class SecretClueTests
    {
        private static int failed;

        private static void Check(bool cond, string name)
        {
            if (!cond)
            {
                failed++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        private static RuinInput MakeInput(int x, int z, int bw, int dw, int bt, int dt, bool inspect)
        {
            return new RuinInput { LocalX = x, LocalZ = z, BaseWaterY = bw, WaterDeltaY = dw, BaseTerrainY = bt, TerrainDeltaY = dt, InspectClue = inspect };
        }

        public static int Main()
        {
            RuinConfig cfg = new RuinConfig("ruin.sunken_gate", "clue.tide_mark", 32, 6, 8, 4);
            RuinState s0 = SecretClueMachine.CreateInitial(10, 12);

            // 1. Normal: water drop + partial dig retains clue, water rise keeps clue
            RuinResult r1 = SecretClueMachine.Evaluate(cfg, s0, MakeInput(0, 31, 10, -4, 12, -1, false));
            Check(r1.Error == RuinError.None && r1.Changed && r1.State.Status == RuinStatus.ClueRetained && r1.State.HasClue && r1.State.RetainedClueKey == "clue.tide_mark", "clue_reveal");

            RuinResult r2 = SecretClueMachine.Evaluate(cfg, r1.State, MakeInput(0, 31, 10, 3, 12, 0, false));
            Check(r2.Error == RuinError.None && r2.State.Status == RuinStatus.ClueRetained && r2.State.HasClue && r2.State.RetainedClueKey == "clue.tide_mark", "clue_retained_on_flood");

            // 2. Boundary unlock + duplicate input idempotency + post-unlock flood
            RuinInput unlockIn = MakeInput(31, 0, 10, -4, 12, -4, false);
            RuinResult r3 = SecretClueMachine.Evaluate(cfg, r2.State, unlockIn);
            Check(r3.Error == RuinError.None && r3.Changed && r3.State.Status == RuinStatus.Unlocked && r3.State.AppliedCount == 3, "boundary_unlock");

            RuinResult rDup = SecretClueMachine.Evaluate(cfg, r3.State, unlockIn);
            Check(rDup.Error == RuinError.None && !rDup.Changed && rDup.State.AppliedCount == r3.State.AppliedCount && rDup.State.Status == RuinStatus.Unlocked, "duplicate_input");

            RuinResult rFlood = SecretClueMachine.Evaluate(cfg, r3.State, MakeInput(1, 1, 20, 0, 12, 0, false));
            Check(rFlood.Error == RuinError.None && rFlood.State.Status == RuinStatus.Unlocked && rFlood.State.HasClue, "unlocked_persists");

            // 3. Extreme valid delta without overflow (int.MaxValue + int.MinValue == -1)
            RuinResult rExt = SecretClueMachine.Evaluate(cfg, s0, MakeInput(0, 0, 6, 0, int.MaxValue, int.MinValue, false));
            Check(rExt.Error == RuinError.None && rExt.State.Status == RuinStatus.Unlocked && rExt.State.LastTerrainY == -1, "extreme_no_overflow");

            // 4. Overflow protection & no partial write
            RuinResult rOvW = SecretClueMachine.Evaluate(cfg, s0, MakeInput(0, 0, int.MaxValue, 1, 12, -4, true));
            Check(rOvW.Error == RuinError.Overflow && !rOvW.Changed && !rOvW.State.HasClue && rOvW.State.AppliedCount == 0 && rOvW.State.LastWaterY == 10, "overflow_water_atomic");

            RuinResult rOvT = SecretClueMachine.Evaluate(cfg, s0, MakeInput(0, 0, 5, 0, int.MinValue, -1, true));
            Check(rOvT.Error == RuinError.Overflow && !rOvT.Changed && !rOvT.State.HasClue && rOvT.State.LastTerrainY == 12, "overflow_terrain_atomic");

            RuinState maxApplied = s0;
            maxApplied.AppliedCount = int.MaxValue;
            RuinResult rOvC = SecretClueMachine.Evaluate(cfg, maxApplied, MakeInput(0, 0, 5, 0, 12, -1, true));
            Check(rOvC.Error == RuinError.Overflow && !rOvC.Changed && !rOvC.State.HasClue && rOvC.State.AppliedCount == int.MaxValue, "overflow_count_atomic");

            // 5. Invalid config/input & error recovery
            RuinResult rBadCfg = SecretClueMachine.Evaluate(new RuinConfig("", "clue.x", 0, 6, 8, -1), s0, unlockIn);
            Check(rBadCfg.Error == RuinError.InvalidConfig && !rBadCfg.Changed && rBadCfg.State.Status == RuinStatus.Locked, "invalid_config");

            RuinResult rBadPos = SecretClueMachine.Evaluate(cfg, s0, MakeInput(32, -1, 5, 0, 12, -4, true));
            Check(rBadPos.Error == RuinError.InvalidInput && !rBadPos.Changed && !rBadPos.State.HasClue, "invalid_chunk_pos_atomic");

            RuinResult rRec = SecretClueMachine.Evaluate(cfg, rBadPos.State, MakeInput(15, 15, 10, 0, 12, 0, true));
            Check(rRec.Error == RuinError.None && rRec.Changed && rRec.State.Status == RuinStatus.ClueRetained && rRec.State.HasClue, "error_recovery");

            Console.WriteLine(failed == 0 ? "PASS" : "FAILED: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
