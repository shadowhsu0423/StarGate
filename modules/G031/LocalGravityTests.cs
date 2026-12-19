using System;

namespace StarGate.Proposals.G031
{
    public static class LocalGravityTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); } }
        private static bool Near(double a, double b, double eps) { return Math.Abs(a - b) <= eps; }
        private static bool NearVec(Vec3 a, Vec3 b, double eps) { return Near(a.X, b.X, eps) && Near(a.Y, b.Y, eps) && Near(a.Z, b.Z, eps); }
        private static bool ValidBasis(GravityFrame f)
        {
            return f.Up.IsFinite() && f.Forward.IsFinite() && f.Right.IsFinite()
                && Near(Vec3.Dot(f.Up, f.Up), 1.0, 1e-9) && Near(Vec3.Dot(f.Forward, f.Forward), 1.0, 1e-9) && Near(Vec3.Dot(f.Right, f.Right), 1.0, 1e-9)
                && Near(Vec3.Dot(f.Up, f.Forward), 0.0, 1e-9) && NearVec(Vec3.Cross(f.Up, f.Forward), f.Right, 1e-9)
                && NearVec(f.GravityDirection, Vec3.Scale(f.Up, -1.0), 1e-9);
        }

        public static int Main()
        {
            GravityConfig cfg = GravityConfig.Default(new Vec3(0.0, 0.0, 0.0));
            LocalGravitySolver s = new LocalGravitySolver(cfg);
            GravityFrame f, prev;
            Check(s.TryStep(new Vec3(0.0, 0.0, 0.0), out f) && f.Status == GravityStatus.CoreDegenerate && ValidBasis(f) && NearVec(f.Up, new Vec3(0.0, 1.0, 0.0), 1e-9), "core_start");
            Check(s.TryStep(new Vec3(10.0, 0.0, 0.0), out f) && f.Status == GravityStatus.Normal && ValidBasis(f) && NearVec(f.Up, new Vec3(1.0, 0.0, 0.0), 1e-9), "normal_eq");
            prev = f;
            Check(s.TryStep(new Vec3(1e-5, 0.0, 0.0), out f) && f.Status == GravityStatus.CoreDegenerate && NearVec(f.Up, prev.Up, 1e-9) && NearVec(f.Forward, prev.Forward, 1e-9), "core_keep");
            s.Reset();
            bool hitNorth = false, hitSouth = false, rightContinuous = true;
            Vec3 lastRight = new Vec3(0.0, 0.0, 0.0);
            for (int i = 0; i <= 36; i++)
            {
                double a = i * (2.0 * Math.PI / 36.0);
                Check(s.TryStep(new Vec3(0.0, Math.Sin(a) * 32.0, Math.Cos(a) * 32.0), out f) && ValidBasis(f), "meridian_" + i);
                if (f.Status == GravityStatus.PoleTransition && f.Up.Y > 0.0) hitNorth = true;
                if (f.Status == GravityStatus.PoleTransition && f.Up.Y < 0.0) hitSouth = true;
                if (i > 0 && Vec3.Dot(lastRight, f.Right) < 0.999) rightContinuous = false;
                lastRight = f.Right;
            }
            Check(hitNorth && hitSouth && rightContinuous, "pole_crossing");
            Check(s.TryStep(new Vec3(0.0, 32.0, 0.0), out f) && s.TryStep(new Vec3(0.0, -32.0, 0.0), out f) && f.Status == GravityStatus.PoleTransition && ValidBasis(f), "antipodal");
            Check(s.TryStep(new Vec3(1e200, 0.0, 0.0), out f) && ValidBasis(f) && NearVec(f.Up, new Vec3(1.0, 0.0, 0.0), 1e-9), "huge_coord");
            prev = s.Current;
            Check(!s.TryStep(new Vec3(double.NaN, 1.0, 0.0), out f) && NearVec(s.Current.Up, prev.Up, 0.0) && NearVec(s.Current.Forward, prev.Forward, 0.0), "nan_atomic");
            Check(!s.TryStep(new Vec3(double.PositiveInfinity, 0.0, 0.0), out f) && NearVec(s.Current.Up, prev.Up, 0.0), "inf_atomic");
            Check(!LocalGravitySolver.TryEvaluate(GravityConfig.Default(new Vec3(-1e308, 0.0, 0.0)), prev, new Vec3(1e308, 0.0, 0.0), out f) && NearVec(f.Up, prev.Up, 0.0), "overflow_sub");
            Check(s.TryStep(new Vec3(3.0, 4.0, 5.0), out f) && f.Status == GravityStatus.Normal && ValidBasis(f), "recover");
            prev = f;
            for (int i = 0; i < 100; i++) Check(s.TryStep(new Vec3(3.0, 4.0, 5.0), out f), "repeat_" + i);
            Check(NearVec(f.Up, prev.Up, 1e-12) && NearVec(f.Forward, prev.Forward, 1e-12) && NearVec(f.Right, prev.Right, 1e-12), "repeat_stable");
            bool badCfgThrew = false;
            try { new LocalGravitySolver(new GravityConfig(new Vec3(0.0, 0.0, 0.0), 0.0, 0.995, new Vec3(0.0, 1.0, 0.0), new Vec3(0.0, 0.0, 1.0))); }
            catch (ArgumentException) { badCfgThrew = true; }
            Check(badCfgThrew, "bad_config");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL_COUNT=" + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
