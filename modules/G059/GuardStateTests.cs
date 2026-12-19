using System;

namespace StarGate.Proposals.G059
{
    public static class GuardStateTests
    {
        private static int _failed;
        public static int Main()
        {
            GuardConfig cfg = new GuardConfig(500, 400, 300, 1000, 12.0, 3.0, 50);
            // 1. Normal: Idle -> Alert -> Attack -> Alert
            GuardSnapshot s = GuardStateMachine.CreateInitial();
            GuardStepResult r = GuardStateMachine.Step(s, cfg, new GuardInput(0, true, 12.0, 0, 1));
            Check(r.Ok && r.Next.Phase == GuardPhase.Alert && r.Next.ElapsedMs == 0, "idle->alert");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(250, true, 3.0, 0, 2));
            Check(r.Ok && r.Next.Phase == GuardPhase.Alert && r.Next.ElapsedMs == 250, "alert-wait");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(250, true, 3.0, 0, 3));
            Check(r.Ok && r.Next.Phase == GuardPhase.Attack && r.Next.AttackCount == 1, "alert->attack");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(400, true, 5.0, 0, 4));
            Check(r.Ok && r.Next.Phase == GuardPhase.Alert && r.Next.ElapsedMs == 0, "attack->alert");
            // 2. Stagger interrupt and recovery
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(500, true, 2.0, 0, 5));
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(100, true, 2.0, 50, 6));
            Check(r.Ok && r.Next.Phase == GuardPhase.Stagger && r.Next.ElapsedMs == 0, "attack->stagger");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(200, false, 0.0, 0, 7));
            Check(r.Ok && r.Next.Phase == GuardPhase.Stagger && r.Next.ElapsedMs == 200, "stagger-hold");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(100, false, 0.0, 0, 8));
            Check(r.Ok && r.Next.Phase == GuardPhase.LostTarget && r.Next.ElapsedMs == 0, "stagger->lost");
            // 3. LostTarget re-acquire and timeout -> Idle
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(400, true, 10.0, 0, 9));
            Check(r.Ok && r.Next.Phase == GuardPhase.Alert, "lost->alert");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(100, false, 0.0, 0, 10));
            Check(r.Ok && r.Next.Phase == GuardPhase.LostTarget, "alert->lost");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(1000, false, 0.0, 0, 11));
            Check(r.Ok && r.Next.Phase == GuardPhase.Idle && r.Next.ElapsedMs == 0, "lost->idle");
            // 4. Duplicate & stale EventSeq rejected without mutation
            GuardSnapshot beforeDup = r.Next;
            r = GuardStateMachine.Step(beforeDup, cfg, new GuardInput(100, true, 1.0, 0, 11));
            Check(!r.Ok && r.Error == GuardError.DuplicateInput && Same(r.Next, beforeDup), "dup-same");
            r = GuardStateMachine.Step(beforeDup, cfg, new GuardInput(100, true, 1.0, 0, 5));
            Check(!r.Ok && r.Error == GuardError.DuplicateInput && Same(r.Next, beforeDup), "dup-stale");
            // 5. Overflow protection (ElapsedMs & AttackCount saturation)
            GuardSnapshot ov = new GuardSnapshot(GuardPhase.Alert, 100, int.MaxValue, 20);
            r = GuardStateMachine.Step(ov, cfg, new GuardInput(int.MaxValue, true, 10.0, 0, 21));
            Check(r.Ok && r.Next.Phase == GuardPhase.Alert && r.Next.ElapsedMs == int.MaxValue, "elapsed-sat");
            r = GuardStateMachine.Step(r.Next, cfg, new GuardInput(1, true, 2.0, 0, 22));
            Check(r.Ok && r.Next.Phase == GuardPhase.Attack && r.Next.AttackCount == int.MaxValue, "attack-sat");
            // 6. Error handling, no partial write, and clean recovery
            GuardSnapshot safe = new GuardSnapshot(GuardPhase.Alert, 120, 2, 30);
            GuardConfig badCfg = new GuardConfig(500, 400, 300, 1000, 3.0, 5.0, 50);
            r = GuardStateMachine.Step(safe, badCfg, new GuardInput(100, true, 2.0, 0, 31));
            Check(!r.Ok && r.Error == GuardError.InvalidConfig && Same(r.Next, safe), "bad-cfg");
            r = GuardStateMachine.Step(safe, cfg, new GuardInput(-1, true, 2.0, 0, 31));
            Check(!r.Ok && r.Error == GuardError.InvalidInput && Same(r.Next, safe), "neg-delta");
            r = GuardStateMachine.Step(safe, cfg, new GuardInput(10, true, double.NaN, 0, 31));
            Check(!r.Ok && r.Error == GuardError.InvalidInput && Same(r.Next, safe), "nan-dist");
            GuardSnapshot badState = new GuardSnapshot(GuardPhase.Alert, -5, 0, 0);
            r = GuardStateMachine.Step(badState, cfg, new GuardInput(10, true, 2.0, 0, 31));
            Check(!r.Ok && r.Error == GuardError.InvalidState && Same(r.Next, badState), "bad-state");
            r = GuardStateMachine.Step(safe, cfg, new GuardInput(380, true, 2.0, 0, 31));
            Check(r.Ok && r.Next.Phase == GuardPhase.Attack && r.Next.AttackCount == 3 && r.Next.LastEventSeq == 31, "recover");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL:" + _failed);
            return _failed == 0 ? 0 : 1;
        }
        private static bool Same(GuardSnapshot a, GuardSnapshot b)
        {
            return a.Phase == b.Phase && a.ElapsedMs == b.ElapsedMs && a.AttackCount == b.AttackCount && a.LastEventSeq == b.LastEventSeq;
        }
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAILED: " + name); } }
    }
}
