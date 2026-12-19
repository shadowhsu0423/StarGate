using System;

namespace StarGate.Proposals.G023
{
    public enum SpawnFailureReason
    {
        None = 0, InvalidInput = 1, InvalidConfig = 2, CoordinateOverflow = 3,
        NoGround = 4, BlockedRadius = 5, InsufficientHeadroom = 6, CliffHazard = 7
    }

    public sealed class SpawnClearanceConfig
    {
        public int Radius { get; private set; }
        public int Headroom { get; private set; }
        public int MaxCliffDrop { get; private set; }
        public int CliffMargin { get; private set; }
        public int ChunkSize { get; private set; }

        public SpawnClearanceConfig(int radius, int headroom, int maxCliffDrop, int cliffMargin, int chunkSize)
        {
            Radius = radius;
            Headroom = headroom;
            MaxCliffDrop = maxCliffDrop;
            CliffMargin = cliffMargin;
            ChunkSize = chunkSize;
        }
    }

    public struct SpawnCheckResult
    {
        public bool IsValid;
        public SpawnFailureReason Reason;
        public int FailX;
        public int FailY;
        public int FailZ;

        public SpawnCheckResult(bool isValid, SpawnFailureReason reason, int failX, int failY, int failZ)
        {
            IsValid = isValid;
            Reason = reason;
            FailX = failX;
            FailY = failY;
            FailZ = failZ;
        }
    }

    public sealed class SpawnClearanceSession
    {
        public bool HasValidSpawn { get; private set; }
        public int SpawnX { get; private set; }
        public int SpawnY { get; private set; }
        public int SpawnZ { get; private set; }

        public SpawnCheckResult TryApply(int x, int y, int z, SpawnClearanceConfig config, Func<int, int, int, bool> isSolid)
        {
            SpawnCheckResult result = SpawnClearance.Evaluate(x, y, z, config, isSolid);
            if (result.IsValid)
            {
                SpawnX = x;
                SpawnY = y;
                SpawnZ = z;
                HasValidSpawn = true;
            }
            return result;
        }
    }

    public static class SpawnClearance
    {
        public static SpawnCheckResult Evaluate(int x, int y, int z, SpawnClearanceConfig config, Func<int, int, int, bool> isSolid)
        {
            if (config == null || isSolid == null)
                return new SpawnCheckResult(false, SpawnFailureReason.InvalidInput, x, y, z);
            if (config.ChunkSize < 1 || config.ChunkSize > 1024 || config.Radius < 0 || config.Headroom < 1 || config.MaxCliffDrop < 0 || config.CliffMargin < 0)
                return new SpawnCheckResult(false, SpawnFailureReason.InvalidConfig, x, y, z);
            long cliffRadius = (long)config.Radius + (long)config.CliffMargin;
            if (cliffRadius > config.ChunkSize || config.Headroom > config.ChunkSize || config.MaxCliffDrop > config.ChunkSize)
                return new SpawnCheckResult(false, SpawnFailureReason.InvalidConfig, x, y, z);
            if ((long)x - cliffRadius < int.MinValue || (long)x + cliffRadius > int.MaxValue ||
                (long)z - cliffRadius < int.MinValue || (long)z + cliffRadius > int.MaxValue ||
                (long)y + (long)config.Headroom - 1L > int.MaxValue || (long)y - 1L - (long)config.MaxCliffDrop < int.MinValue)
                return new SpawnCheckResult(false, SpawnFailureReason.CoordinateOverflow, x, y, z);
            if (!isSolid(x, y - 1, z))
                return new SpawnCheckResult(false, SpawnFailureReason.NoGround, x, y - 1, z);
            long rSq = (long)config.Radius * (long)config.Radius;
            for (int dy = 0; dy < config.Headroom; dy++)
                for (int dx = -config.Radius; dx <= config.Radius; dx++)
                    for (int dz = -config.Radius; dz <= config.Radius; dz++)
                        if ((long)dx * dx + (long)dz * dz <= rSq && isSolid(x + dx, y + dy, z + dz))
                            return new SpawnCheckResult(false, dy == 0 ? SpawnFailureReason.BlockedRadius : SpawnFailureReason.InsufficientHeadroom, x + dx, y + dy, z + dz);
            int cr = (int)cliffRadius;
            long crSq = cliffRadius * cliffRadius;
            for (int dx = -cr; dx <= cr; dx++)
                for (int dz = -cr; dz <= cr; dz++)
                {
                    if ((long)dx * dx + (long)dz * dz > crSq) continue;
                    bool supported = false;
                    for (int drop = 0; drop <= config.MaxCliffDrop && !supported; drop++)
                        supported = isSolid(x + dx, y - 1 - drop, z + dz);
                    if (!supported)
                        return new SpawnCheckResult(false, SpawnFailureReason.CliffHazard, x + dx, y - 1, z + dz);
                }
            return new SpawnCheckResult(true, SpawnFailureReason.None, 0, 0, 0);
        }
    }
}
