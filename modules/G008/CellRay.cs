using System;

namespace StarGate.Proposals.CellRay
{
    public struct CellCoord
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public CellCoord(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public bool Equals(CellCoord other)
        {
            return X == other.X && Y == other.Y && Z == other.Z;
        }
    }

    public struct RayVec3
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public RayVec3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    public enum RayStatus { Miss, Hit, StartedInSolid, InvalidInput }

    public struct CellRayHit
    {
        public readonly RayStatus Status;
        public readonly CellCoord HitCell;
        public readonly CellCoord PlaceCell;
        public readonly bool HasPlaceCell;
        public readonly double Distance;
        public readonly int Steps;

        public CellRayHit(RayStatus status, CellCoord hitCell, CellCoord placeCell, bool hasPlaceCell, double distance, int steps)
        {
            Status = status;
            HitCell = hitCell;
            PlaceCell = placeCell;
            HasPlaceCell = hasPlaceCell;
            Distance = distance;
            Steps = steps;
        }
    }

    public sealed class CellRayConfig
    {
        public readonly double MaxDistance;
        public readonly int MaxSteps;
        public readonly double Epsilon;

        public CellRayConfig(double maxDistance, int maxSteps, double epsilon)
        {
            MaxDistance = maxDistance;
            MaxSteps = maxSteps;
            Epsilon = epsilon;
        }

        public static CellRayConfig Default()
        {
            return new CellRayConfig(32.0, 128, 1e-9);
        }
    }

    public static class CellRayCaster
    {
        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }

        public static CellRayHit Cast(RayVec3 origin, RayVec3 direction, Func<CellCoord, bool> isSolid, CellRayConfig config)
        {
            CellCoord zero = new CellCoord(0, 0, 0);
            if (isSolid == null || config == null ||
                !IsFinite(origin.X) || !IsFinite(origin.Y) || !IsFinite(origin.Z) ||
                !IsFinite(direction.X) || !IsFinite(direction.Y) || !IsFinite(direction.Z) ||
                !IsFinite(config.MaxDistance) || config.MaxDistance <= 0.0 ||
                config.MaxSteps <= 0 || !IsFinite(config.Epsilon) || config.Epsilon < 0.0)
            {
                return new CellRayHit(RayStatus.InvalidInput, zero, zero, false, 0.0, 0);
            }
            double eps = config.Epsilon;
            double len = Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y + direction.Z * direction.Z);
            if (!IsFinite(len) || len <= eps)
                return new CellRayHit(RayStatus.InvalidInput, zero, zero, false, 0.0, 0);
            double dx = direction.X / len, dy = direction.Y / len, dz = direction.Z / len;
            int cx = (int)Math.Floor(origin.X), cy = (int)Math.Floor(origin.Y), cz = (int)Math.Floor(origin.Z);
            if (dx < -eps && origin.X == cx) cx -= 1;
            if (dy < -eps && origin.Y == cy) cy -= 1;
            if (dz < -eps && origin.Z == cz) cz -= 1;
            CellCoord current = new CellCoord(cx, cy, cz);
            if (isSolid(current))
                return new CellRayHit(RayStatus.StartedInSolid, current, zero, false, 0.0, 0);
            int sx = dx > eps ? 1 : (dx < -eps ? -1 : 0);
            int sy = dy > eps ? 1 : (dy < -eps ? -1 : 0);
            int sz = dz > eps ? 1 : (dz < -eps ? -1 : 0);
            double tdx = sx != 0 ? Math.Abs(1.0 / dx) : double.PositiveInfinity;
            double tdy = sy != 0 ? Math.Abs(1.0 / dy) : double.PositiveInfinity;
            double tdz = sz != 0 ? Math.Abs(1.0 / dz) : double.PositiveInfinity;
            double tmx = sx != 0 ? ((sx > 0 ? cx + 1.0 : cx) - origin.X) / dx : double.PositiveInfinity;
            double tmy = sy != 0 ? ((sy > 0 ? cy + 1.0 : cy) - origin.Y) / dy : double.PositiveInfinity;
            double tmz = sz != 0 ? ((sz > 0 ? cz + 1.0 : cz) - origin.Z) / dz : double.PositiveInfinity;
            for (int step = 1; step <= config.MaxSteps; step++)
            {
                CellCoord prev = current;
                double dist;
                if (tmx <= tmy + eps && tmx <= tmz + eps) { dist = tmx; cx += sx; tmx += tdx; }
                else if (tmy <= tmz + eps) { dist = tmy; cy += sy; tmy += tdy; }
                else { dist = tmz; cz += sz; tmz += tdz; }
                if (dist > config.MaxDistance + eps) break;
                current = new CellCoord(cx, cy, cz);
                if (isSolid(current))
                    return new CellRayHit(RayStatus.Hit, current, prev, true, dist, step);
            }
            return new CellRayHit(RayStatus.Miss, zero, zero, false, config.MaxDistance, 0);
        }
    }
}
