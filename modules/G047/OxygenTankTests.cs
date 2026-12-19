using System;

namespace StarGate.Proposals.G047
{
    public static class OxygenTankTests
    {
        private static int failures;
        private static void Check(bool ok, string name) { if (!ok) { failures++; Console.Error.WriteLine("FAIL: " + name); } }
        private static bool Near(double a, double b) { return Math.Abs(a - b) <= 1e-9; }

        public static int Main()
        {
            OxygenConfig bad, cfg;
            Check(!OxygenConfig.TryCreate(0.0, 2.0, 10.0, 0.3, 0.1, 5.0, out bad), "cfg.maxZero");
            Check(!OxygenConfig.TryCreate(100.0, 2.0, 10.0, 0.2, 0.2, 5.0, out bad), "cfg.ratioOrder");
            Check(!OxygenConfig.TryCreate(100.0, double.NaN, 10.0, 0.3, 0.1, 5.0, out bad), "cfg.nan");
            Check(OxygenConfig.TryCreate(100.0, 2.0, 10.0, 0.3, 0.1, 5.0, out cfg), "cfg.valid");
            OxygenState s = OxygenTank.CreateInitialState(cfg);
            Check(Near(s.CurrentOxygen, 100.0) && s.Alert == OxygenAlert.Normal, "init");
            OxygenStepResult r1 = OxygenTank.Step(cfg, s, 1L, 35.0, true, false);
            Check(r1.Status == OxygenStepStatus.Applied && Near(r1.State.CurrentOxygen, 30.0) &&
                r1.State.Alert == OxygenAlert.Low && r1.AlertChanged && Near(r1.SuffocationDamage, 0.0), "warn.low");
            OxygenStepResult r2 = OxygenTank.Step(cfg, r1.State, 2L, 10.0, true, false);
            Check(r2.Status == OxygenStepStatus.Applied && Near(r2.State.CurrentOxygen, 10.0) &&
                r2.State.Alert == OxygenAlert.Critical && r2.AlertChanged, "warn.critical");
            OxygenStepResult r3 = OxygenTank.Step(cfg, r2.State, 3L, 8.0, true, false);
            Check(r3.Status == OxygenStepStatus.Applied && Near(r3.State.CurrentOxygen, 0.0) &&
                r3.State.Alert == OxygenAlert.Depleted && Near(r3.SuffocationDamage, 15.0), "depleted.damage");
            OxygenStepResult dup = OxygenTank.Step(cfg, r3.State, 3L, 10.0, true, false);
            Check(dup.Status == OxygenStepStatus.DuplicateIgnored && dup.State.LastSequenceId == 3L &&
                Near(dup.State.CurrentOxygen, 0.0) && Near(dup.SuffocationDamage, 0.0), "dup.step");
            OxygenStepResult ovf = OxygenTank.Step(cfg, r3.State, 4L, double.MaxValue, true, false);
            OxygenStepResult neg = OxygenTank.Step(cfg, r3.State, 4L, -1.0, true, false);
            Check(ovf.Status == OxygenStepStatus.InvalidInput && ovf.State.LastSequenceId == 3L &&
                neg.Status == OxygenStepStatus.InvalidInput && neg.State.LastSequenceId == 3L, "err.noPartialWrite");
            OxygenStepResult sup = OxygenTank.Step(cfg, r3.State, 4L, 2.0, true, true);
            Check(sup.Status == OxygenStepStatus.Applied && Near(sup.State.CurrentOxygen, 20.0) &&
                sup.State.Alert == OxygenAlert.Low && sup.AlertChanged, "recover.airSupply");
            OxygenStepResult inst = OxygenTank.RefillInstant(cfg, sup.State, 5L, double.MaxValue);
            OxygenStepResult dupInst = OxygenTank.RefillInstant(cfg, inst.State, 5L, 50.0);
            Check(inst.Status == OxygenStepStatus.Applied && Near(inst.State.CurrentOxygen, 100.0) &&
                inst.State.Alert == OxygenAlert.Normal && dupInst.Status == OxygenStepStatus.DuplicateIgnored, "refill.clampAndDup");
            OxygenStepResult zeroDt = OxygenTank.Step(cfg, inst.State, 6L, 0.0, false, false);
            OxygenStepResult bigRef = OxygenTank.Step(cfg, sup.State, 7L, 1e300, false, false);
            Check(zeroDt.Status == OxygenStepStatus.Applied && Near(zeroDt.State.CurrentOxygen, 100.0) &&
                bigRef.Status == OxygenStepStatus.Applied && Near(bigRef.State.CurrentOxygen, 100.0), "boundary.zeroAndHuge");
            Console.WriteLine(failures == 0 ? "PASS: G047 OxygenTankTests" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
