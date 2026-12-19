using System;

namespace StarGate.Proposals.SpawnFinder
{
    public enum CellKind { Empty, Solid, Liquid, Hazard }
    public enum SpawnFailure { None, InvalidConfig, WorldNull, NoSafeSpot, BudgetExceeded }

    public struct VoxelCoord
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;
        public VoxelCoord(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(VoxelCoord other) { return X == other.X && Y == other.Y && Z == other.Z; }
    }

    public interface ISpawnWorld
    {
        CellKind GetCell(int x, int y, int z);
        bool HasValidBed(int x, int y, int z);
    }

    public sealed class SpawnConfig
    {
        public int MaxRadius = 6;
        public int MaxVerticalOffset = 3;
        public int MaxChecks = 512;
        public int Headroom = 2;
        public int MinY = -64;
        public int MaxY = 256;
    }

    public struct SpawnResult
    {
        public readonly bool Found;
        public readonly VoxelCoord Position;
        public readonly bool UsedBed;
        public readonly SpawnFailure Failure;
        public readonly int CheckedCount;
        public SpawnResult(bool found, VoxelCoord pos, bool usedBed, SpawnFailure failure, int checkedCount)
        {
            Found = found; Position = pos; UsedBed = usedBed; Failure = failure; CheckedCount = checkedCount;
        }
    }

    public static class SpawnFinder
    {
        private static readonly int[] BedDx = new int[] { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] BedDz = new int[] { 0, 0, 1, -1, 1, -1, 1, -1 };

        public static SpawnResult Find(ISpawnWorld world, VoxelCoord fallbackOrigin, VoxelCoord? bedPos, SpawnConfig config)
        {
            if (world == null) return new SpawnResult(false, fallbackOrigin, false, SpawnFailure.WorldNull, 0);
            if (config == null || config.MaxRadius < 0 || config.MaxRadius > 64 || config.MaxVerticalOffset < 0 ||
                config.MaxVerticalOffset > 32 || config.MaxChecks <= 0 || config.MaxChecks > 100000 ||
                config.Headroom < 2 || config.Headroom > 8 || config.MinY >= config.MaxY)
            {
                return new SpawnResult(false, fallbackOrigin, false, SpawnFailure.InvalidConfig, 0);
            }
            int checks = 0;
            if (bedPos.HasValue && world.HasValidBed(bedPos.Value.X, bedPos.Value.Y, bedPos.Value.Z))
            {
                VoxelCoord b = bedPos.Value;
                int bedVert = Math.Min(1, config.MaxVerticalOffset);
                for (int i = 0; i < BedDx.Length; i++)
                {
                    VoxelCoord found;
                    int s = TryColumn(world, b.X + BedDx[i], b.Y, b.Z + BedDz[i], bedVert, config, ref checks, out found);
                    if (s == 1) return new SpawnResult(true, found, true, SpawnFailure.None, checks);
                    if (s == -1) return new SpawnResult(false, fallbackOrigin, false, SpawnFailure.BudgetExceeded, checks);
                }
            }
            for (int r = 0; r <= config.MaxRadius; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                        VoxelCoord found;
                        int s = TryColumn(world, fallbackOrigin.X + dx, fallbackOrigin.Y, fallbackOrigin.Z + dz, config.MaxVerticalOffset, config, ref checks, out found);
                        if (s == 1) return new SpawnResult(true, found, false, SpawnFailure.None, checks);
                        if (s == -1) return new SpawnResult(false, fallbackOrigin, false, SpawnFailure.BudgetExceeded, checks);
                    }
                }
            }
            return new SpawnResult(false, fallbackOrigin, false, SpawnFailure.NoSafeSpot, checks);
        }

        private static int TryColumn(ISpawnWorld world, int x, int baseY, int z, int maxDy, SpawnConfig cfg, ref int checks, out VoxelCoord found)
        {
            found = new VoxelCoord(x, baseY, z);
            for (int step = 0; step <= maxDy; step++)
            {
                for (int sign = 0; sign < (step == 0 ? 1 : 2); sign++)
                {
                    if (checks >= cfg.MaxChecks) return -1;
                    checks++;
                    int y = sign == 0 ? baseY + step : baseY - step;
                    if (IsSafe(world, x, y, z, cfg)) { found = new VoxelCoord(x, y, z); return 1; }
                }
            }
            return 0;
        }

        private static bool IsSafe(ISpawnWorld world, int x, int y, int z, SpawnConfig cfg)
        {
            if (y - 1 < cfg.MinY || y + cfg.Headroom - 1 > cfg.MaxY) return false;
            if (world.GetCell(x, y - 1, z) != CellKind.Solid) return false;
            for (int h = 0; h < cfg.Headroom; h++)
            {
                if (world.GetCell(x, y + h, z) != CellKind.Empty) return false;
            }
            return true;
        }
    }
}
