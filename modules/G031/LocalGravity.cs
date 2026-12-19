using System;

namespace StarGate.Proposals.G031
{
    public enum GravityStatus { Normal, CoreDegenerate, PoleTransition }

    public struct Vec3
    {
        public readonly double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public bool IsFinite() { return !(double.IsNaN(X) || double.IsInfinity(X) || double.IsNaN(Y) || double.IsInfinity(Y) || double.IsNaN(Z) || double.IsInfinity(Z)); }
        public static Vec3 Add(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 Sub(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 Scale(Vec3 v, double s) { return new Vec3(v.X * s, v.Y * s, v.Z * s); }
        public static double Dot(Vec3 a, Vec3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static Vec3 Cross(Vec3 a, Vec3 b) { return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public static bool TryNormalize(Vec3 v, double minLen, out Vec3 unit)
        {
            unit = new Vec3(0.0, 0.0, 0.0);
            if (!v.IsFinite()) return false;
            double m = Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z)));
            if (m == 0.0) return false;
            double sx = v.X / m, sy = v.Y / m, sz = v.Z / m;
            double len = Math.Sqrt(sx * sx + sy * sy + sz * sz);
            if (m <= minLen / len) return false;
            unit = new Vec3(sx / len, sy / len, sz / len);
            return unit.IsFinite();
        }
    }

    public struct GravityConfig
    {
        public readonly Vec3 Center, FallbackUp, FallbackForward;
        public readonly double CoreEpsilon, PoleCosThreshold;
        public GravityConfig(Vec3 center, double coreEpsilon, double poleCosThreshold, Vec3 fallbackUp, Vec3 fallbackForward)
        {
            Center = center; CoreEpsilon = coreEpsilon; PoleCosThreshold = poleCosThreshold; FallbackUp = fallbackUp; FallbackForward = fallbackForward;
        }
        public static GravityConfig Default(Vec3 center) { return new GravityConfig(center, 1e-4, 0.995, new Vec3(0.0, 1.0, 0.0), new Vec3(0.0, 0.0, 1.0)); }
        public bool IsValid()
        {
            Vec3 u, f;
            if (!Center.IsFinite() || double.IsNaN(CoreEpsilon) || double.IsInfinity(CoreEpsilon) || CoreEpsilon <= 0.0) return false;
            if (double.IsNaN(PoleCosThreshold) || double.IsInfinity(PoleCosThreshold) || PoleCosThreshold <= 0.0 || PoleCosThreshold > 1.0) return false;
            return Vec3.TryNormalize(FallbackUp, 1e-12, out u) && Vec3.TryNormalize(FallbackForward, 1e-12, out f) && Math.Abs(Vec3.Dot(u, f)) < 0.999;
        }
    }

    public struct GravityFrame
    {
        public readonly Vec3 Up, GravityDirection, Forward, Right;
        public readonly GravityStatus Status;
        public readonly bool IsInitialized;
        public GravityFrame(Vec3 up, Vec3 forward, Vec3 right, GravityStatus status, bool isInitialized)
        {
            Up = up; GravityDirection = Vec3.Scale(up, -1.0); Forward = forward; Right = right; Status = status; IsInitialized = isInitialized;
        }
    }

    public sealed class LocalGravitySolver
    {
        public GravityConfig Config { get; private set; }
        public GravityFrame Current { get; private set; }
        public LocalGravitySolver(GravityConfig config) { if (!config.IsValid()) throw new ArgumentException("Invalid GravityConfig.", "config"); Config = config; Reset(); }
        public void Reset()
        {
            Vec3 u, f, r;
            Vec3.TryNormalize(Config.FallbackUp, 1e-12, out u);
            BuildBasis(u, Config.FallbackForward, new Vec3(1.0, 0.0, 0.0), out f, out r);
            Current = new GravityFrame(u, f, r, GravityStatus.CoreDegenerate, false);
        }
        public bool TryStep(Vec3 position, out GravityFrame frame)
        {
            GravityFrame next;
            if (!TryEvaluate(Config, Current, position, out next)) { frame = Current; return false; }
            Current = next; frame = next; return true;
        }
        public static bool TryEvaluate(GravityConfig config, GravityFrame previous, Vec3 position, out GravityFrame next)
        {
            next = previous;
            if (!config.IsValid() || !position.IsFinite()) return false;
            Vec3 offset = Vec3.Sub(position, config.Center);
            if (!offset.IsFinite()) return false;
            Vec3 baseUp, baseFwd, baseRight, newUp;
            if (previous.IsInitialized && Vec3.TryNormalize(previous.Up, 1e-6, out baseUp) && previous.Forward.IsFinite() && previous.Right.IsFinite())
                BuildBasis(baseUp, previous.Forward, previous.Right, out baseFwd, out baseRight);
            else { Vec3.TryNormalize(config.FallbackUp, 1e-12, out baseUp); BuildBasis(baseUp, config.FallbackForward, new Vec3(1.0, 0.0, 0.0), out baseFwd, out baseRight); }
            if (!Vec3.TryNormalize(offset, config.CoreEpsilon, out newUp)) { next = new GravityFrame(baseUp, baseFwd, baseRight, GravityStatus.CoreDegenerate, true); return true; }
            double dot = Vec3.Dot(baseUp, newUp);
            bool antipodal = dot < -0.999999;
            Vec3 transported;
            if (dot > 0.999999) transported = baseFwd;
            else if (antipodal) transported = Vec3.Sub(Vec3.Scale(baseRight, 2.0 * Vec3.Dot(baseFwd, baseRight)), baseFwd);
            else { Vec3 k = Vec3.Cross(baseUp, newUp); transported = Vec3.Add(Vec3.Add(Vec3.Scale(baseFwd, dot), Vec3.Cross(k, baseFwd)), Vec3.Scale(k, Vec3.Dot(k, baseFwd) / (1.0 + dot))); }
            Vec3 fwd, right;
            BuildBasis(newUp, transported, baseRight, out fwd, out right);
            GravityStatus status = (antipodal || Math.Abs(newUp.Y) >= config.PoleCosThreshold) ? GravityStatus.PoleTransition : GravityStatus.Normal;
            next = new GravityFrame(newUp, fwd, right, status, true);
            return true;
        }
        private static void BuildBasis(Vec3 up, Vec3 hintForward, Vec3 hintRight, out Vec3 forward, out Vec3 right)
        {
            Vec3 proj = Vec3.Sub(hintForward, Vec3.Scale(up, Vec3.Dot(hintForward, up)));
            if (!Vec3.TryNormalize(proj, 1e-9, out forward) && !Vec3.TryNormalize(Vec3.Cross(hintRight, up), 1e-9, out forward))
            {
                Vec3 axis = Math.Abs(up.Y) < 0.9 ? new Vec3(0.0, 1.0, 0.0) : new Vec3(1.0, 0.0, 0.0);
                Vec3.TryNormalize(Vec3.Cross(axis, up), 1e-12, out forward);
            }
            Vec3.TryNormalize(Vec3.Cross(up, forward), 1e-12, out right);
            forward = Vec3.Cross(right, up);
        }
    }
}
