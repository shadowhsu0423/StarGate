using System;

namespace StarGate.Proposals.G043
{
    public static class ClockStepTests
    {
        private static int failures;

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        public static int Main()
        {
            ClockConfig cfg = new ClockConfig(20000, 100000, 3);
            ClockState s = ClockStep.CreateInitial(false);

            StepResult r = ClockStep.Advance(cfg, s, 10000);
            Check(r.Status == ClockStatus.Ok && r.StepsToRun == 0 && r.NextState.AccumulatorMicros == 10000 && Math.Abs(r.InterpolationAlpha - 0.5) < 1e-9, "substep");
            r = ClockStep.Advance(cfg, r.NextState, 35000);
            Check(r.Status == ClockStatus.Ok && r.StepsToRun == 2 && r.NextState.AccumulatorMicros == 5000 && r.NextState.TotalSteps == 2 && !r.WasCapped, "multistep");
            s = r.NextState;

            StepResult z1 = ClockStep.Advance(cfg, s, 0);
            StepResult z2 = ClockStep.Advance(cfg, z1.NextState, 0);
            Check(z1.StepsToRun == 0 && z2.NextState.AccumulatorMicros == 5000 && z2.NextState.TotalSteps == 2, "dup_zero");
            ClockState p1 = ClockStep.SetPaused(s, true);
            ClockState p2 = ClockStep.SetPaused(p1, true);
            Check(p2.IsPaused && p2.AccumulatorMicros == 5000 && p2.TotalSteps == 2, "dup_pause");
            r = ClockStep.Advance(cfg, p2, 80000);
            Check(r.Status == ClockStatus.Ok && r.WasPaused && r.StepsToRun == 0 && r.NextState.AccumulatorMicros == 5000 && r.NextState.TotalSteps == 2, "paused_hold");
            ClockState resumed = ClockStep.SetPaused(ClockStep.SetPaused(r.NextState, false), false);
            r = ClockStep.Advance(cfg, resumed, 15000);
            Check(r.Status == ClockStatus.Ok && !r.WasPaused && r.StepsToRun == 1 && r.NextState.AccumulatorMicros == 0 && r.NextState.TotalSteps == 3, "resume_exact");
            s = r.NextState;

            r = ClockStep.Advance(cfg, s, 500000);
            Check(r.Status == ClockStatus.Ok && r.StepsToRun == 3 && r.WasCapped && r.NextState.AccumulatorMicros == 0 && r.NextState.TotalSteps == 6, "hitch_cap");
            r = ClockStep.Advance(cfg, r.NextState, long.MaxValue);
            Check(r.Status == ClockStatus.Ok && r.StepsToRun == 3 && r.WasCapped && r.NextState.AccumulatorMicros == 0 && r.NextState.TotalSteps == 9, "max_delta_cap");
            s = r.NextState;

            StepResult badCfg = ClockStep.Advance(new ClockConfig(0, 100000, 3), s, 20000);
            Check(badCfg.Status == ClockStatus.InvalidConfig && badCfg.NextState.TotalSteps == 9, "invalid_cfg");
            StepResult badState = ClockStep.Advance(cfg, new ClockState(-1, 0, false), 20000);
            Check(badState.Status == ClockStatus.InvalidState && badState.NextState.AccumulatorMicros == -1, "invalid_state");
            StepResult neg = ClockStep.Advance(cfg, s, -500);
            Check(neg.Status == ClockStatus.NegativeDelta && neg.NextState.TotalSteps == 9 && neg.NextState.AccumulatorMicros == 0, "neg_delta");
            StepResult recovered = ClockStep.Advance(cfg, neg.NextState, 20000);
            Check(recovered.Status == ClockStatus.Ok && recovered.StepsToRun == 1 && recovered.NextState.TotalSteps == 10, "recover_after_err");

            ClockState nearMaxSteps = new ClockState(0, long.MaxValue, false);
            StepResult ovSteps = ClockStep.Advance(cfg, nearMaxSteps, 20000);
            Check(ovSteps.Status == ClockStatus.Overflow && ovSteps.StepsToRun == 0 && ovSteps.NextState.TotalSteps == long.MaxValue, "overflow_steps");
            ClockState nearMaxAccum = new ClockState(long.MaxValue - 10, 0, false);
            StepResult ovAccum = ClockStep.Advance(cfg, nearMaxAccum, 20000);
            Check(ovAccum.Status == ClockStatus.Overflow && ovAccum.NextState.AccumulatorMicros == long.MaxValue - 10, "overflow_accum");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
