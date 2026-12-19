using System;
namespace StarGate.Proposals.G030
{
    public struct Vec3d
    {
        public readonly double X, Y, Z;
        public Vec3d(double x, double y, double z) { X = x; Y = y; Z = z; }
        public bool IsFinite() { return !double.IsNaN(X) && !double.IsInfinity(X) && !double.IsNaN(Y) && !double.IsInfinity(Y) && !double.IsNaN(Z) && !double.IsInfinity(Z); }
    }

    public struct Vec3f
    {
        public readonly float X, Y, Z;
        public Vec3f(float x, float y, float z) { X = x; Y = y; Z = z; }
        public bool IsFinite() { return !float.IsNaN(X) && !float.IsInfinity(X) && !float.IsNaN(Y) && !float.IsInfinity(Y) && !float.IsNaN(Z) && !float.IsInfinity(Z); }
    }

    public struct ShiftDelta
    {
        public readonly long X, Y, Z;
        public ShiftDelta(long x, long y, long z) { X = x; Y = y; Z = z; }
        public bool IsZero { get { return X == 0L && Y == 0L && Z == 0L; } }
    }

    public sealed class OriginConfig
    {
        public const long HardMaxOrigin = 1000000000000L;
        public readonly int ChunkSize;
        public readonly float ShiftThreshold;
        public readonly long MaxAbsOrigin;
        public readonly bool ShiftY;

        public OriginConfig(int chunkSize, float shiftThreshold, long maxAbsOrigin, bool shiftY)
        {
            if (chunkSize <= 0) throw new ArgumentOutOfRangeException("chunkSize");
            if (float.IsNaN(shiftThreshold) || float.IsInfinity(shiftThreshold) || shiftThreshold < chunkSize)
                throw new ArgumentOutOfRangeException("shiftThreshold");
            if (maxAbsOrigin < chunkSize || maxAbsOrigin > HardMaxOrigin)
                throw new ArgumentOutOfRangeException("maxAbsOrigin");
            ChunkSize = chunkSize; ShiftThreshold = shiftThreshold; MaxAbsOrigin = maxAbsOrigin; ShiftY = shiftY;
        }
    }

    public sealed class WorldOriginState
    {
        private readonly OriginConfig _cfg;
        private long _ox, _oy, _oz, _shifts;
        public OriginConfig Config { get { return _cfg; } }
        public long OriginX { get { return _ox; } }
        public long OriginY { get { return _oy; } }
        public long OriginZ { get { return _oz; } }
        public long ShiftCount { get { return _shifts; } }

        public WorldOriginState(OriginConfig config, long originX, long originY, long originZ)
        {
            if (config == null) throw new ArgumentNullException("config");
            _cfg = config;
            if (!TrySetOrigin(originX, originY, originZ)) throw new ArgumentOutOfRangeException("originX");
        }

        public bool TrySetOrigin(long originX, long originY, long originZ)
        {
            if (!ValidOrigin(originX) || !ValidOrigin(originY) || !ValidOrigin(originZ)) return false;
            _ox = originX; _oy = originY; _oz = originZ;
            return true;
        }

        public bool TryWorldToLocal(Vec3d world, out Vec3f local)
        {
            local = default(Vec3f);
            if (!world.IsFinite()) return false;
            Vec3f r = new Vec3f((float)(world.X - _ox), (float)(world.Y - _oy), (float)(world.Z - _oz));
            if (!r.IsFinite()) return false;
            local = r; return true;
        }

        public bool TryLocalToWorld(Vec3f local, out Vec3d world)
        {
            world = default(Vec3d);
            if (!local.IsFinite()) return false;
            Vec3d r = new Vec3d((double)_ox + local.X, (double)_oy + local.Y, (double)_oz + local.Z);
            if (!r.IsFinite()) return false;
            world = r; return true;
        }

        public bool TryEvaluateShift(Vec3f focusLocal, out ShiftDelta delta)
        {
            delta = default(ShiftDelta);
            if (!focusLocal.IsFinite()) return false;
            bool need = Math.Abs(focusLocal.X) >= _cfg.ShiftThreshold || Math.Abs(focusLocal.Z) >= _cfg.ShiftThreshold
                || (_cfg.ShiftY && Math.Abs(focusLocal.Y) >= _cfg.ShiftThreshold);
            if (!need) return true;
            long dx, dy = 0L, dz;
            if (!TryAxis(focusLocal.X, _ox, out dx) || !TryAxis(focusLocal.Z, _oz, out dz)) return false;
            if (_cfg.ShiftY && !TryAxis(focusLocal.Y, _oy, out dy)) return false;
            delta = new ShiftDelta(dx, dy, dz);
            return true;
        }

        public bool TryApplyShift(Vec3f focusLocal, Vec3f[] locals, out ShiftDelta delta)
        {
            if (!TryEvaluateShift(focusLocal, out delta)) return false;
            if (delta.IsZero) return true;
            if (locals != null)
            {
                Vec3f[] next = new Vec3f[locals.Length];
                for (int i = 0; i < locals.Length; i++)
                {
                    if (!locals[i].IsFinite()) { delta = default(ShiftDelta); return false; }
                    Vec3f s = new Vec3f((float)((double)locals[i].X - delta.X), (float)((double)locals[i].Y - delta.Y), (float)((double)locals[i].Z - delta.Z));
                    if (!s.IsFinite()) { delta = default(ShiftDelta); return false; }
                    next[i] = s;
                }
                Array.Copy(next, locals, next.Length);
            }
            _ox += delta.X; _oy += delta.Y; _oz += delta.Z; _shifts++;
            return true;
        }

        private bool ValidOrigin(long v) { return v >= -_cfg.MaxAbsOrigin && v <= _cfg.MaxAbsOrigin && (v % _cfg.ChunkSize == 0L); }
        private bool TryAxis(double val, long origin, out long delta)
        {
            delta = 0L;
            if (Math.Abs(val) > (double)_cfg.MaxAbsOrigin * 2.0) return false;
            long step = (long)Math.Truncate(val / _cfg.ChunkSize) * _cfg.ChunkSize;
            if (step > _cfg.MaxAbsOrigin - origin || step < -_cfg.MaxAbsOrigin - origin) return false;
            delta = step; return true;
        }
    }
}
