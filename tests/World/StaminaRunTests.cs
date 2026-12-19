using System;

namespace StarGate.Proposals.G048
{
    public static class StaminaRunTests
    {
        private static int _failed;

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                _failed++;
                Console.Error.WriteLine("FAIL: " + name);
            }
        }

        private static bool Near(float a, float b)
        {
            return Math.Abs(a - b) < 1e-4f;
        }

        public static int Main()
        {
            StaminaConfig cfg = new StaminaConfig(100f, 25f, 20f, 30f, 1f);
            StaminaState s;
            Check(StaminaRun.TryCreateInitial(cfg, out s) && Near(s.Current, 100f) && !s.IsExhausted, "init");
            StepResult r = StaminaRun.Step(s, cfg, true, true, 2f);
            Check(r.Status == StaminaStatus.Ok && r.State.IsSprinting && Near(r.State.Current, 50f), "drain");
            StepResult stand = StaminaRun.Step(r.State, cfg, true, false, 0.5f);
            Check(stand.Status == StaminaStatus.Ok && !stand.State.IsSprinting && Near(stand.State.Current, 50f) && Near(stand.State.RegenDelayRemaining, 0.5f), "stand_delay");
            StepResult ex = StaminaRun.Step(r.State, cfg, true, true, 3f);
            Check(ex.Status == StaminaStatus.Ok && ex.ExhaustedEntered && ex.State.IsExhausted && Near(ex.State.Current, 0f), "exhaust_enter");
            StepResult locked1 = StaminaRun.Step(ex.State, cfg, true, true, 2f);
            Check(locked1.Status == StaminaStatus.Ok && locked1.State.IsExhausted && !locked1.State.IsSprinting && Near(locked1.State.Current, 20f), "exhaust_locked");
            StepResult locked2 = StaminaRun.Step(locked1.State, cfg, true, true, 0f);
            Check(locked2.Status == StaminaStatus.Ok && locked2.State.IsExhausted && Near(locked2.State.Current, 20f), "repeat_zero_dt");
            StepResult cleared = StaminaRun.Step(locked2.State, cfg, true, true, 0.5f);
            Check(cleared.Status == StaminaStatus.Ok && cleared.ExhaustedCleared && !cleared.State.IsExhausted && Near(cleared.State.Current, 30f), "exhaust_clear");
            StepResult resume = StaminaRun.Step(cleared.State, cfg, true, true, 0.5f);
            Check(resume.Status == StaminaStatus.Ok && resume.State.IsSprinting && Near(resume.State.Current, 17.5f), "resume_sprint");
            StepResult bigDrain = StaminaRun.Step(resume.State, cfg, true, true, float.MaxValue);
            Check(bigDrain.Status == StaminaStatus.Ok && bigDrain.State.IsExhausted && Near(bigDrain.State.Current, 0f), "overflow_drain");
            StepResult bigRegen = StaminaRun.Step(bigDrain.State, cfg, false, false, float.MaxValue);
            Check(bigRegen.Status == StaminaStatus.Ok && !bigRegen.State.IsExhausted && Near(bigRegen.State.Current, 100f), "overflow_regen");
            StaminaState badInit;
            StaminaConfig badCfg = new StaminaConfig(100f, 25f, 20f, 120f, 1f);
            Check(!StaminaRun.TryCreateInitial(badCfg, out badInit), "bad_cfg_init");
            StepResult e1 = StaminaRun.Step(r.State, badCfg, true, true, 1f);
            StepResult e2 = StaminaRun.Step(r.State, cfg, true, true, -1f);
            StepResult e3 = StaminaRun.Step(r.State, cfg, true, true, float.NaN);
            StepResult e4 = StaminaRun.Step(new StaminaState(-5f, false, false, 0f), cfg, false, false, 1f);
            Check(e1.Status == StaminaStatus.InvalidConfig && Near(e1.State.Current, r.State.Current), "err_cfg_keep");
            Check(e2.Status == StaminaStatus.InvalidDelta && Near(e2.State.Current, r.State.Current), "err_neg_dt_keep");
            Check(e3.Status == StaminaStatus.InvalidDelta && Near(e3.State.Current, r.State.Current), "err_nan_dt_keep");
            Check(e4.Status == StaminaStatus.InvalidState && Near(e4.State.Current, -5f), "err_state_keep");
            StepResult recovered = StaminaRun.Step(e2.State, cfg, false, false, 2f);
            Check(recovered.Status == StaminaStatus.Ok && Near(recovered.State.Current, 70f), "err_recover");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
