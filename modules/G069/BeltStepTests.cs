using System;

namespace StarGate.Proposals.G069
{
    public static class BeltStepTests
    {
        private static void Check(bool cond, string name) { if (!cond) throw new Exception("FAIL: " + name); }

        public static int Main()
        {
            BeltConfig cfg = new BeltConfig(32);
            // 1. Normal chain advance + 2. End blockage
            BeltState s1 = new BeltState(new int[] { 1, 2, -1 }, new int[] { -1, -1, -1 }, new string[] { "item.ore", "item.coal", null }, new byte[3], 0, 0, false);
            StepResult r1 = BeltStepper.Step(s1, cfg, 1);
            Check(r1.Status == StepStatus.Ok && r1.MovedCount == 2 && r1.BlockedCount == 0 && r1.State.Items[0] == null && r1.State.Items[1] == "item.ore" && r1.State.Items[2] == "item.coal", "normal");
            Check(s1.Items[0] == "item.ore", "immutable");
            BeltState blocked = new BeltState(new int[] { 1, 2, -1 }, new int[] { -1, -1, -1 }, new string[] { "item.ore", "item.coal", "item.iron" }, new byte[3], 0, 0, false);
            StepResult rb = BeltStepper.Step(blocked, cfg, 1);
            Check(rb.Status == StepStatus.Ok && rb.MovedCount == 0 && rb.BlockedCount == 3 && rb.State.Items[2] == "item.iron", "end.block");

            // 3. Cross merge fairness
            BeltState m1 = new BeltState(new int[] { 2, 2, 3, -1 }, new int[] { -1, -1, -1, -1 }, new string[] { "item.ore", "item.coal", null, null }, new byte[4], 0, 0, false);
            StepResult rm1 = BeltStepper.Step(m1, cfg, 1);
            Check(rm1.Status == StepStatus.Ok && rm1.MovedCount == 1 && rm1.BlockedCount == 1 && rm1.State.Items[2] == "item.ore" && rm1.State.Toggle[2] == 1, "merge.1");
            BeltState m2 = new BeltState(rm1.State.Next, rm1.State.AltNext, new string[] { "item.iron", rm1.State.Items[1], rm1.State.Items[2], rm1.State.Items[3] }, rm1.State.Toggle, rm1.State.StepCount, rm1.State.LastTickId, true);
            StepResult rm2 = BeltStepper.Step(m2, cfg, 2);
            Check(rm2.Status == StepStatus.Ok && rm2.MovedCount == 2 && rm2.BlockedCount == 1 && rm2.State.Items[2] == "item.coal" && rm2.State.Items[3] == "item.ore" && rm2.State.Toggle[2] == 0, "merge.2");

            // 4. Cross split fallback on blocked end
            BeltState sp = new BeltState(new int[] { 1, -1, -1 }, new int[] { 2, -1, -1 }, new string[] { "item.ore", "item.iron", null }, new byte[3], 0, 0, false);
            StepResult rsp = BeltStepper.Step(sp, cfg, 1);
            Check(rsp.Status == StepStatus.Ok && rsp.MovedCount == 1 && rsp.BlockedCount == 1 && rsp.State.Items[2] == "item.ore" && rsp.State.Toggle[0] == 1, "split.fallback");

            // 5. Duplicate input + 6. Overflow + 7. Boundary & error recovery
            StepResult dup = BeltStepper.Step(r1.State, cfg, 1);
            Check(dup.Status == StepStatus.Duplicate && dup.State.StepCount == 1 && dup.State.Items[2] == "item.coal", "duplicate");
            BeltState maxS = new BeltState(new int[] { -1 }, new int[] { -1 }, new string[] { "item.ore" }, new byte[1], long.MaxValue, 1, true);
            StepResult ovf = BeltStepper.Step(maxS, cfg, 2);
            Check(ovf.Status == StepStatus.Overflow && ovf.State.StepCount == long.MaxValue && ovf.State.Items[0] == "item.ore", "overflow");
            BeltState badLoop = new BeltState(new int[] { 0 }, new int[] { -1 }, new string[] { "item.ore" }, new byte[1], 0, 0, false);
            Check(BeltStepper.Step(badLoop, cfg, 1).Status == StepStatus.InvalidInput, "self.loop");
            Check(BeltStepper.Step(r1.State, new BeltConfig(2), 2).Status == StepStatus.InvalidInput, "max.nodes");
            Check(BeltStepper.Step(r1.State, cfg, 0).Status == StepStatus.InvalidInput && r1.State.Items[1] == "item.ore", "bad.tick");
            StepResult rec = BeltStepper.Step(r1.State, cfg, 2);
            Check(rec.Status == StepStatus.Ok && rec.MovedCount == 0 && rec.BlockedCount == 2 && rec.State.StepCount == 2, "recover");
            Console.WriteLine("G069 BeltStepTests PASS");
            return 0;
        }
    }
}
