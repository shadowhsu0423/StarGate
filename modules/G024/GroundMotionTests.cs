using System;
namespace StarGate.Proposals.G024
{
    public static class GroundMotionTests
    {
        private static int _failures;
        private static void Check(bool condition, string name) { if (!condition) { _failures++; Console.WriteLine("FAIL: " + name); } }
        private static bool Near(double a, double b, double eps) { return Math.Abs(a - b) <= eps; }
        private static MotionState RunSteps(MotionConfig cfg, double mx, double mz, Vec3 n, int steps, double dt)
        {
            MotionState s = new MotionState(new Vec3(0, 0, 0), new Vec3(0, 0, 0), MotionMode.Idle);
            MotionError err;
            for (int i = 0; i < steps; i++) { Check(GroundMotion.TryStep(s, new MotionInput(mx, mz, dt, n), cfg, out s, out err) && err == MotionError.None, "step"); }
            return s;
        }
        public static int Main()
        {
            MotionConfig cfg = MotionConfig.Default();
            Vec3 up = new Vec3(0, 1, 0), slope30 = new Vec3(-0.5, Math.Sqrt(3.0) * 0.5, 0), slope60 = new Vec3(-Math.Sqrt(3.0) * 0.5, 0.5, 0);
            MotionState s0 = new MotionState(new Vec3(0, 0, 0), new Vec3(0, 0, 0), MotionMode.Idle), s1, s2;
            MotionError err;
            s1 = RunSteps(cfg, 1, 0, up, 10, 0.05);
            s2 = RunSteps(cfg, 1, 1, up, 10, 0.05);
            Check(Near(s1.Velocity.Length(), cfg.MaxSpeed, 1e-9) && Near(s2.Velocity.Length(), cfg.MaxSpeed, 1e-9), "diagonal_clamped");
            Check(GroundMotion.TryStep(s0, new MotionInput(0.03, 0.03, 0.05, up), cfg, out s1, out err) && s1.Mode == MotionMode.Idle && s1.Velocity.Length() == 0.0, "deadzone");
            s1 = RunSteps(cfg, 1, 0, slope30, 10, 0.05);
            double dotUp = s1.Velocity.X * slope30.X + s1.Velocity.Y * slope30.Y + s1.Velocity.Z * slope30.Z;
            Check(s1.Mode == MotionMode.Walking && s1.Velocity.Y > 0.0 && Near(dotUp, 0.0, 1e-9) && Near(s1.Velocity.Length(), cfg.MaxSpeed * cfg.UphillScale, 1e-9), "slope_uphill");
            s2 = RunSteps(cfg, -1, 0, slope30, 10, 0.05);
            Check(s2.Mode == MotionMode.Walking && s2.Velocity.Y < 0.0 && Near(s2.Velocity.Length(), cfg.MaxSpeed, 1e-9), "slope_downhill");
            s1 = RunSteps(cfg, 1, 0, slope60, 10, 0.05);
            Check(s1.Mode == MotionMode.Sliding && s1.Velocity.Y < 0.0 && Near(s1.Velocity.Length(), cfg.SlideSpeed, 1e-9), "slope_steep_slide");
            MotionState f30 = RunSteps(cfg, 1, 1, up, 15, 1.0 / 30.0), f60 = RunSteps(cfg, 1, 1, up, 30, 1.0 / 60.0), f120 = RunSteps(cfg, 1, 1, up, 60, 1.0 / 120.0);
            Check(Near(f30.Position.Length(), 2.25, 1e-9) && Near(f60.Position.Length(), 2.25, 1e-9) && Near(f120.Position.Length(), 2.25, 1e-9), "framerate_independence");
            MotionState saved = new MotionState(new Vec3(10, 2, -5), new Vec3(1, 0, 0), MotionMode.Walking);
            Check(GroundMotion.TryStep(saved, new MotionInput(1, 0, 0.0, up), cfg, out s1, out err) && err == MotionError.None && s1.Position.X == 10.0, "zero_dt");
            Check(!GroundMotion.TryStep(saved, new MotionInput(double.NaN, 0, 0.05, up), cfg, out s1, out err) && err == MotionError.InvalidInput && s1.Position.X == 10.0, "nan_no_partial_write");
            Check(!GroundMotion.TryStep(saved, new MotionInput(1, 0, -0.01, up), cfg, out s1, out err) && err == MotionError.InvalidInput && s1.Position.X == 10.0, "neg_dt");
            Check(!GroundMotion.TryStep(saved, new MotionInput(1, 0, 0.05, new Vec3(0, 0, 0)), cfg, out s1, out err) && err == MotionError.InvalidNormal && s1.Position.X == 10.0, "zero_normal");
            Check(!GroundMotion.TryStep(saved, new MotionInput(1e200, 0, 0.05, up), cfg, out s1, out err) && err == MotionError.NumericOverflow && s1.Position.X == 10.0, "input_overflow");
            MotionState nearLim = new MotionState(new Vec3(cfg.PositionLimit - 0.1, 0, 0), new Vec3(6, 0, 0), MotionMode.Walking);
            Check(!GroundMotion.TryStep(nearLim, new MotionInput(1, 0, 0.1, up), cfg, out s1, out err) && err == MotionError.NumericOverflow && s1.Position.X == nearLim.Position.X, "pos_overflow");
            Check(!GroundMotion.TryStep(saved, new MotionInput(1, 0, 0.05, up), new MotionConfig(0, 1, 1, 45, 1, 1, 0, 0.1, 100), out s1, out err) && err == MotionError.InvalidConfig && s1.Position.X == 10.0, "invalid_config");
            Check(GroundMotion.TryStep(saved, new MotionInput(1, 0, 0.05, up), cfg, out s1, out err) && err == MotionError.None && s1.Position.X > 10.0, "error_recovery");
            Check(GroundMotion.TryStep(saved, new MotionInput(1, 0, 0.05, up), cfg, out s2, out err) && s1.Position.X == s2.Position.X && s1.Velocity.X == s2.Velocity.X, "duplicate_determinism");
            s2 = RunSteps(cfg, 1, 1, up, 200, 0.05);
            Check(s2.Position.IsFinite() && Near(s2.Velocity.Length(), cfg.MaxSpeed, 1e-9), "repeated_bounded");
            Console.WriteLine(_failures == 0 ? "PASS" : ("FAILED: " + _failures));
            return _failures == 0 ? 0 : 1;
        }
    }
}
