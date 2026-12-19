using System;

namespace StarGate.Proposals.G025
{
    public static class JumpWindowTests
    {
        private static int failures;
        public static int Main()
        {
            JumpConfig cfg = new JumpConfig(0.12f, 0.15f, 0.20f);
            TestCoyoteAndAntiDoubleJump(cfg);
            TestBufferAndRepeatHold(cfg);
            TestZeroBoundsAndOverflow();
            TestErrorRecoveryAndNoPartialWrite(cfg);
            Console.WriteLine(failures == 0 ? "G025 PASS" : "G025 FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }
        private static void TestCoyoteAndAntiDoubleJump(JumpConfig cfg)
        {
            JumpState s = StepOk(JumpWindow.CreateInitialState(), cfg, true, false, 0.016f, false, "ground");
            s = StepOk(s, cfg, false, false, 0.05f, false, "air-coyote");
            s = StepOk(s, cfg, false, true, 0.05f, true, "coyote-jump");
            s = StepOk(s, cfg, false, false, 0.01f, false, "release-air");
            s = StepOk(s, cfg, false, true, 0.01f, false, "anti-double-air");
            s = StepOk(s, cfg, true, false, 0.05f, false, "early-land");
            s = StepOk(s, cfg, true, true, 0.05f, false, "cooldown-block");
            s = StepOk(s, cfg, true, false, 0.10f, true, "cooldown-release-buffer");
            s = StepOk(JumpWindow.CreateInitialState(), cfg, true, false, 0.016f, false, "coyote-setup");
            StepOk(s, cfg, false, true, 0.12f, false, "coyote-expired");
        }
        private static void TestBufferAndRepeatHold(JumpConfig cfg)
        {
            JumpState s = StepOk(JumpWindow.CreateInitialState(), cfg, false, true, 0.016f, false, "air-buffer");
            s = StepOk(s, cfg, false, true, 0.05f, false, "hold-air");
            s = StepOk(s, cfg, true, true, 0.05f, true, "land-triggers-buffer");
            StepOk(s, cfg, true, true, 0.25f, false, "hold-no-repeat");
        }
        private static void TestZeroBoundsAndOverflow()
        {
            JumpConfig zero = new JumpConfig(0f, 0f, 0f);
            JumpState s = StepOk(JumpWindow.CreateInitialState(), zero, true, true, 0f, true, "zero-ground");
            s = StepOk(s, zero, true, true, 0.016f, false, "zero-hold");
            s = StepOk(s, zero, false, false, 0.016f, false, "zero-air-rel");
            StepOk(s, zero, false, true, float.MaxValue, false, "max-dt-no-overflow");
        }
        private static void TestErrorRecoveryAndNoPartialWrite(JumpConfig cfg)
        {
            JumpState s = StepOk(JumpWindow.CreateInitialState(), cfg, true, false, 0.016f, false, "err-setup");
            ExpectFail(s, cfg, new JumpInput(false, true, -0.01f), JumpError.InvalidDelta, "neg-dt");
            ExpectFail(s, cfg, new JumpInput(false, true, float.NaN), JumpError.InvalidDelta, "nan-dt");
            ExpectFail(s, cfg, new JumpInput(false, true, float.PositiveInfinity), JumpError.InvalidDelta, "inf-dt");
            ExpectFail(s, new JumpConfig(-1f, 0.1f, 0.1f), new JumpInput(true, true, 0.016f), JumpError.InvalidConfig, "neg-cfg");
            ExpectFail(new JumpState(float.NaN, 0f, 0f, false), cfg, new JumpInput(true, true, 0.016f), JumpError.InvalidState, "nan-state");
            StepOk(s, cfg, false, true, 0.05f, true, "recover-after-error");
        }
        private static JumpState StepOk(JumpState s, JumpConfig c, bool g, bool h, float dt, bool want, string name)
        {
            JumpStepResult r;
            bool ok = JumpWindow.TryStep(s, c, new JumpInput(g, h, dt), out r);
            Check(ok && r.Error == JumpError.None && r.JumpTriggered == want, name);
            return r.NextState;
        }
        private static void ExpectFail(JumpState s, JumpConfig c, JumpInput i, JumpError err, string name)
        {
            JumpStepResult r;
            bool ok = JumpWindow.TryStep(s, c, i, out r);
            bool same = Same(s.CoyoteRemaining, r.NextState.CoyoteRemaining) && Same(s.BufferRemaining, r.NextState.BufferRemaining)
                && Same(s.CooldownRemaining, r.NextState.CooldownRemaining) && s.WasJumpHeld == r.NextState.WasJumpHeld;
            Check(!ok && !r.JumpTriggered && r.Error == err && same, name);
        }
        private static bool Same(float a, float b) { return (float.IsNaN(a) && float.IsNaN(b)) || a == b; }
        private static void Check(bool cond, string name) { if (!cond) { failures++; Console.WriteLine("FAIL: " + name); } }
    }
}
