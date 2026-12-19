using System;
namespace StarGate.Proposals.G030
{
    public static class WorldOriginTests
    {
        private static int _fail;
        private static void Check(bool cond, string name) { if (!cond) { _fail++; Console.Error.WriteLine("FAIL: " + name); } }
        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-4; }
        public static int Main()
        {
            bool threw = false;
            try { new OriginConfig(0, 512f, 1024L, true); } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "invalid_config");

            OriginConfig cfg = new OriginConfig(32, 512f, 1000000000000L, true);
            long far = 100000000000L;
            WorldOriginState st = new WorldOriginState(cfg, far, 0L, -far);
            Vec3d wA = new Vec3d(far + 10.25, 1.5, -far - 5.75);
            Vec3d wB = new Vec3d(far + 12.75, 4.0, -far - 2.25);
            Vec3f lA, lB;
            Check(st.TryWorldToLocal(wA, out lA), "far_w2l_A");
            Check(st.TryWorldToLocal(wB, out lB), "far_w2l_B");
            Check(Near(lA.X, 10.25) && Near(lA.Y, 1.5) && Near(lA.Z, -5.75), "far_precision");

            Vec3f[] ents = new Vec3f[] { lA, lB };
            ShiftDelta d;
            Check(st.TryApplyShift(new Vec3f(511.9f, 0f, 0f), ents, out d) && d.IsZero && st.ShiftCount == 0L, "below_threshold");
            Check(st.TryApplyShift(new Vec3f(640.5f, -64.25f, 512f), ents, out d) && d.X == 640L && d.Y == -64L && d.Z == 512L, "shift_normal");
            Check(Near(ents[1].X - ents[0].X, 2.5) && Near(ents[1].Y - ents[0].Y, 2.5) && Near(ents[1].Z - ents[0].Z, 3.5), "relative_pos");

            Vec3d rtA;
            Check(st.TryLocalToWorld(ents[0], out rtA) && Near(rtA.X, wA.X) && Near(rtA.Y, wA.Y) && Near(rtA.Z, wA.Z), "roundtrip_world");
            Check(st.TryApplyShift(new Vec3f(0.5f, -0.25f, 0f), ents, out d) && d.IsZero && st.ShiftCount == 1L, "repeat_idempotent");

            Vec3f snap0 = ents[0];
            Vec3f[] bad = new Vec3f[] { snap0, new Vec3f(float.NaN, 0f, 0f) };
            Check(!st.TryApplyShift(new Vec3f(640f, 0f, 0f), bad, out d) && bad[0].X == snap0.X && st.ShiftCount == 1L, "no_partial_write");
            Check(!st.TryApplyShift(new Vec3f(float.MaxValue, 0f, 0f), ents, out d) && !st.TrySetOrigin(33L, 0L, 0L), "overflow_and_align");

            WorldOriginState edge = new WorldOriginState(new OriginConfig(32, 512f, 1024L, false), 992L, 0L, 0L);
            Check(edge.TryApplyShift(new Vec3f(0f, 999f, 0f), null, out d) && d.IsZero, "shiftY_disabled");
            Check(!edge.TryApplyShift(new Vec3f(512f, 0f, 0f), null, out d) && edge.OriginX == 992L, "max_bound_guard");
            Check(edge.TryApplyShift(new Vec3f(-512f, 0f, 0f), null, out d) && edge.OriginX == 480L, "error_recovery");
            Console.WriteLine(_fail == 0 ? "PASS" : "FAIL=" + _fail);
            return _fail == 0 ? 0 : 1;
        }
    }
}
