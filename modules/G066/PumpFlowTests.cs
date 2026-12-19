using System;

namespace StarGate.Proposals.G066
{
    public static class PumpFlowTests
    {
        private static int failures;

        public static int Main()
        {
            TestConservation();
            TestBoundaries();
            TestOverflowAndErrorRecovery();
            TestDuplicateInputs();
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void TestConservation()
        {
            PumpConfig cfg = new PumpConfig(10, 3, 50);
            PumpState s0 = new PumpState(40, 10, 5, 0);
            PumpStepResult r0 = PumpFlow.Step(cfg, s0, new PumpTickInput(20, 1));
            Check(r0.Ok && r0.Pumped == 10 && r0.EnergyConsumed == 30 && !r0.EnergyShortage && !r0.SourceDepleted, "normal");
            CheckConserved(s0, 20, r0, 3, "normal_conserved");
            PumpConfig cfg2 = new PumpConfig(10, 4, 50);
            PumpState s1 = new PumpState(30, 3, 0, 0);
            PumpStepResult r1 = PumpFlow.Step(cfg2, s1, new PumpTickInput(8, 1));
            Check(r1.Ok && r1.Pumped == 2 && r1.EnergyConsumed == 8 && r1.NextState.EnergyStored == 3 && r1.EnergyShortage, "shortage");
            CheckConserved(s1, 8, r1, 4, "shortage_conserved");
            PumpState s2 = new PumpState(3, 40, 2, 10);
            PumpStepResult r2 = PumpFlow.Step(cfg2, s2, new PumpTickInput(0, 2));
            Check(r2.Ok && r2.Pumped == 3 && r2.EnergyConsumed == 12 && r2.NextState.EnergyStored == 28 && !r2.EnergyShortage && r2.SourceDepleted, "deplete");
            CheckConserved(s2, 0, r2, 4, "deplete_conserved");
        }

        private static void TestBoundaries()
        {
            PumpConfig cfg = new PumpConfig(5, 2, 10);
            PumpState s0 = new PumpState(20, 1, 8, 0);
            PumpStepResult r0 = PumpFlow.Step(cfg, s0, new PumpTickInput(5, 0));
            Check(r0.Ok && r0.Pumped == 0 && r0.NextState.EnergyStored == 6, "zero_ticks");
            PumpStepResult rCap = PumpFlow.Step(cfg, r0.NextState, new PumpTickInput(0, 1));
            Check(rCap.Ok && rCap.Pumped == 2 && rCap.NextState.OutputFluid == 10 && !rCap.EnergyShortage, "cap_limit");
            PumpStepResult rFree = PumpFlow.Step(new PumpConfig(int.MaxValue, 0, 100), new PumpState(7, 0, 0, 0), new PumpTickInput(0, int.MaxValue));
            Check(rFree.Ok && rFree.Pumped == 7 && rFree.EnergyConsumed == 0 && rFree.SourceDepleted, "zero_cost_big_ticks");
        }

        private static void TestOverflowAndErrorRecovery()
        {
            PumpConfig cfg = new PumpConfig(10, 2, 50);
            PumpState s0 = new PumpState(10, int.MaxValue - 1, 0, long.MaxValue - 1);
            PumpStepResult e0 = PumpFlow.Step(new PumpConfig(0, 2, 50), s0, new PumpTickInput(0, 1));
            Check(!e0.Ok && e0.Error == PumpError.InvalidConfig && Same(s0, e0.NextState), "bad_cfg");
            PumpStepResult e1 = PumpFlow.Step(cfg, s0, new PumpTickInput(5, 1));
            Check(!e1.Ok && e1.Error == PumpError.Overflow && Same(s0, e1.NextState) && e1.Pumped == 0, "energy_overflow");
            PumpStepResult e2 = PumpFlow.Step(cfg, s0, new PumpTickInput(0, 1));
            Check(!e2.Ok && e2.Error == PumpError.Overflow && Same(s0, e2.NextState), "total_overflow");
            PumpStepResult e3 = PumpFlow.Step(cfg, new PumpState(10, 10, 0, 0), new PumpTickInput(-1, 1));
            Check(!e3.Ok && e3.Error == PumpError.NegativeInput && e3.NextState.EnergyStored == 10, "neg_input");
            PumpStepResult rec = PumpFlow.Step(cfg, e3.NextState, new PumpTickInput(4, 1));
            Check(rec.Ok && rec.Pumped == 7 && rec.EnergyConsumed == 14 && rec.NextState.EnergyStored == 0, "recover");
        }

        private static void TestDuplicateInputs()
        {
            PumpConfig cfg = new PumpConfig(5, 2, 20);
            PumpState s0 = new PumpState(4, 10, 0, 0);
            PumpTickInput inp = new PumpTickInput(2, 1);
            PumpStepResult a = PumpFlow.Step(cfg, s0, inp);
            PumpStepResult b = PumpFlow.Step(cfg, s0, inp);
            Check(a.Ok && b.Ok && Same(a.NextState, b.NextState) && a.Pumped == b.Pumped, "dup_pure");
            PumpStepResult c = PumpFlow.Step(cfg, a.NextState, inp);
            Check(c.Ok && c.Pumped == 0 && c.EnergyConsumed == 0 && c.SourceDepleted && c.NextState.SourceFluid == 0, "dup_depleted");
        }

        private static void CheckConserved(PumpState s0, int addedEnergy, PumpStepResult r, int energyPerUnit, string name)
        {
            bool fluidOk = (long)s0.SourceFluid + s0.OutputFluid == (long)r.NextState.SourceFluid + r.NextState.OutputFluid && r.NextState.TotalPumped - s0.TotalPumped == r.Pumped;
            bool energyOk = (long)s0.EnergyStored + addedEnergy == (long)r.NextState.EnergyStored + r.EnergyConsumed && r.EnergyConsumed == (long)r.Pumped * energyPerUnit;
            Check(fluidOk && energyOk, name);
        }

        private static bool Same(PumpState a, PumpState b)
        {
            return a.SourceFluid == b.SourceFluid && a.EnergyStored == b.EnergyStored && a.OutputFluid == b.OutputFluid && a.TotalPumped == b.TotalPumped;
        }

        private static void Check(bool cond, string name)
        {
            if (!cond) { failures++; Console.WriteLine("FAIL: " + name); }
        }
    }
}
