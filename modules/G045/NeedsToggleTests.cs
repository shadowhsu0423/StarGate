using System;

namespace StarGate.Proposals.G045
{
    public static class NeedsToggleTests
    {
        private static int _failures;
        private static void Check(bool cond, string name)
        {
            if (cond) return;
            _failures++;
            Console.Error.WriteLine("FAIL: " + name);
        }

        public static int Main()
        {
            NeedsConfig cfg = new NeedsConfig(100, 100, 2, 3, 1);
            NeedsResult r = NeedsToggle.Create(cfg, true, true);
            Check(r.Ok && r.State.Hunger == 100 && r.State.Thirst == 100 && r.State.Penalty == 0, "create");
            r = NeedsToggle.Step(r.State, cfg, 10);
            Check(r.Ok && r.State.Hunger == 80 && r.State.Thirst == 70 && r.State.Penalty == 0, "normal_step");
            r = NeedsToggle.Step(r.State, cfg, 40);
            Check(r.Ok && r.State.Hunger == 0 && r.State.Thirst == 0 && r.State.Penalty == 80, "starve_penalty");

            NeedsResult offH = NeedsToggle.SetEnabled(r.State, NeedKind.Hunger, false);
            NeedsResult offH2 = NeedsToggle.SetEnabled(offH.State, NeedKind.Hunger, false);
            Check(offH.Ok && offH2.Ok && !offH2.State.HungerEnabled && offH2.State.Penalty == 80, "dup_disable");
            NeedsResult offBoth = NeedsToggle.SetEnabled(offH2.State, NeedKind.Thirst, false);
            NeedsResult steppedOff = NeedsToggle.Step(offBoth.State, cfg, 50);
            Check(steppedOff.Ok && steppedOff.State.Hunger == 0 && steppedOff.State.Thirst == 0 && steppedOff.State.Penalty == 80, "disabled_no_penalty");
            NeedsResult initOff = NeedsToggle.Create(cfg, false, false);
            NeedsResult initOffStep = NeedsToggle.Step(initOff.State, cfg, 100);
            Check(initOffStep.Ok && initOffStep.State.Hunger == 100 && initOffStep.State.Thirst == 100 && initOffStep.State.Penalty == 0, "init_disabled");

            NeedsResult zeroDt = NeedsToggle.Step(r.State, cfg, 0);
            Check(zeroDt.Ok && zeroDt.State.Penalty == r.State.Penalty, "zero_delta");
            NeedsResult rest = NeedsToggle.Restore(r.State, cfg, NeedKind.Hunger, int.MaxValue);
            Check(rest.Ok && rest.State.Hunger == 100 && rest.State.Thirst == 0, "restore_clamp");
            NeedsConfig big = new NeedsConfig(10, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue);
            NeedsResult bigR = NeedsToggle.Step(NeedsToggle.Create(big, true, false).State, big, int.MaxValue);
            Check(bigR.Ok && bigR.State.Hunger == 0 && bigR.State.Thirst == 10 && bigR.State.Penalty == int.MaxValue, "overflow_safe");

            Check(!NeedsToggle.Create(new NeedsConfig(0, 10, 1, 1, 1), true, true).Ok, "bad_config");
            NeedsState snap = rest.State;
            NeedsResult badDt = NeedsToggle.Step(snap, cfg, -1);
            NeedsResult badAmt = NeedsToggle.Restore(snap, cfg, NeedKind.Thirst, -5);
            NeedsResult badKind = NeedsToggle.SetEnabled(snap, (NeedKind)99, false);
            Check(!badDt.Ok && badDt.Error == NeedsError.InvalidDelta && badDt.State.Hunger == snap.Hunger, "bad_delta_no_write");
            Check(!badAmt.Ok && badAmt.Error == NeedsError.InvalidAmount && badAmt.State.Thirst == snap.Thirst, "bad_amt_no_write");
            Check(!badKind.Ok && badKind.Error == NeedsError.InvalidNeed && badKind.State.Penalty == snap.Penalty, "bad_kind_no_write");
            NeedsResult rec = NeedsToggle.Step(badKind.State, cfg, 1);
            Check(rec.Ok && rec.State.Hunger == 98 && rec.State.Thirst == 0 && rec.State.Penalty == 81, "error_recovery");
            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
