using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G039
{
    public struct GridPos : IEquatable<GridPos>
    {
        public readonly int X, Y, Z;
        public GridPos(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(GridPos other) { return X == other.X && Y == other.Y && Z == other.Z; }
        public override bool Equals(object obj) { return obj is GridPos && Equals((GridPos)obj); }
        public override int GetHashCode() { unchecked { return (((X * 397) ^ Y) * 397) ^ Z; } }
    }

    [Flags]
    public enum PreviewFlags { None = 0, InvalidInput = 1, InsufficientMaterial = 2, Collision = 4, PlayerOverlap = 8 }

    public sealed class PreviewConfig
    {
        public readonly int ChunkSize, MinY, MaxY, MaxBatch, MaxCells;
        public PreviewConfig(int chunkSize, int minY, int maxY, int maxBatch, int maxCells)
        {
            if (chunkSize <= 0 || maxY <= minY || maxBatch <= 0 || maxCells <= 0) throw new ArgumentOutOfRangeException("chunkSize");
            ChunkSize = chunkSize; MinY = minY; MaxY = maxY; MaxBatch = maxBatch; MaxCells = maxCells;
        }
        public static PreviewConfig CreateDefault() { return new PreviewConfig(32, 0, 256, 64, 512); }
    }

    public sealed class BuildRequest
    {
        public readonly GridPos Origin, Size, PlayerOrigin, PlayerSize;
        public readonly int BatchCount;
        public readonly IDictionary<string, int> RecipeCosts;
        public BuildRequest(GridPos origin, GridPos size, GridPos playerOrigin, GridPos playerSize, int batchCount, IDictionary<string, int> recipeCosts)
        {
            Origin = origin; Size = size; PlayerOrigin = playerOrigin; PlayerSize = playerSize; BatchCount = batchCount; RecipeCosts = recipeCosts;
        }
    }

    public sealed class PreviewResult
    {
        public readonly PreviewFlags Flags;
        public readonly bool CanPlace;
        public readonly int ChunkX, ChunkZ;
        public readonly string MissingItemKey;
        public readonly long MissingAmount;
        public PreviewResult(PreviewFlags flags, int chunkX, int chunkZ, string missingItemKey, long missingAmount)
        {
            Flags = flags; CanPlace = flags == PreviewFlags.None; ChunkX = chunkX; ChunkZ = chunkZ; MissingItemKey = missingItemKey; MissingAmount = missingAmount;
        }
    }

    public sealed class BuildPreviewMachine
    {
        private readonly PreviewConfig config;
        public PreviewResult Current { get; private set; }
        public BuildPreviewMachine(PreviewConfig config) { if (config == null) throw new ArgumentNullException("config"); this.config = config; }

        public static PreviewResult Evaluate(PreviewConfig config, BuildRequest req, IDictionary<string, int> inventory, ICollection<GridPos> occupied)
        {
            if (config == null || req == null) return new PreviewResult(PreviewFlags.InvalidInput, 0, 0, null, 0);
            int cx = FloorDiv(req.Origin.X, config.ChunkSize), cz = FloorDiv(req.Origin.Z, config.ChunkSize);
            if (req.Size.X <= 0 || req.Size.Y <= 0 || req.Size.Z <= 0 || req.PlayerSize.X <= 0 || req.PlayerSize.Y <= 0 || req.PlayerSize.Z <= 0 ||
                req.BatchCount <= 0 || req.BatchCount > config.MaxBatch)
                return new PreviewResult(PreviewFlags.InvalidInput, cx, cz, null, 0);
            long xy = (long)req.Size.X * req.Size.Y;
            long maxX = (long)req.Origin.X + req.Size.X, maxY = (long)req.Origin.Y + req.Size.Y, maxZ = (long)req.Origin.Z + req.Size.Z;
            long pMaxX = (long)req.PlayerOrigin.X + req.PlayerSize.X, pMaxY = (long)req.PlayerOrigin.Y + req.PlayerSize.Y, pMaxZ = (long)req.PlayerOrigin.Z + req.PlayerSize.Z;
            if (xy > config.MaxCells || xy * req.Size.Z > config.MaxCells || req.Origin.Y < config.MinY || maxY > config.MaxY ||
                maxX > int.MaxValue || maxY > int.MaxValue || maxZ > int.MaxValue || pMaxX > int.MaxValue || pMaxY > int.MaxValue || pMaxZ > int.MaxValue)
                return new PreviewResult(PreviewFlags.InvalidInput, cx, cz, null, 0);
            PreviewFlags flags = PreviewFlags.None;
            if (req.Origin.X < pMaxX && maxX > req.PlayerOrigin.X && req.Origin.Y < pMaxY && maxY > req.PlayerOrigin.Y && req.Origin.Z < pMaxZ && maxZ > req.PlayerOrigin.Z)
                flags |= PreviewFlags.PlayerOverlap;
            if (occupied != null)
                foreach (GridPos c in occupied)
                    if (c.X >= req.Origin.X && c.X < maxX && c.Y >= req.Origin.Y && c.Y < maxY && c.Z >= req.Origin.Z && c.Z < maxZ) { flags |= PreviewFlags.Collision; break; }
            string missingKey = null; long missingAmt = 0;
            if (req.RecipeCosts != null)
                foreach (KeyValuePair<string, int> kv in req.RecipeCosts)
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value < 0) { flags |= PreviewFlags.InvalidInput; continue; }
                    int have = 0;
                    if (inventory != null && inventory.TryGetValue(kv.Key, out have) && have < 0) { flags |= PreviewFlags.InvalidInput; continue; }
                    long need = (long)kv.Value * req.BatchCount;
                    if (have < need) { flags |= PreviewFlags.InsufficientMaterial; if (missingKey == null) { missingKey = kv.Key; missingAmt = need - have; } }
                }
            return new PreviewResult(flags, cx, cz, missingKey, missingAmt);
        }

        public PreviewResult Update(BuildRequest req, IDictionary<string, int> inventory, ICollection<GridPos> occupied)
        {
            Current = Evaluate(config, req, inventory, occupied);
            return Current;
        }

        public bool TryCommit(BuildRequest req, IDictionary<string, int> inventory, ICollection<GridPos> occupied)
        {
            if (!Update(req, inventory, occupied).CanPlace) return false;
            if (req.RecipeCosts != null && inventory != null)
                foreach (KeyValuePair<string, int> kv in req.RecipeCosts)
                    if (kv.Value > 0) inventory[kv.Key] = inventory[kv.Key] - (int)((long)kv.Value * req.BatchCount);
            if (occupied != null)
                for (int x = req.Origin.X; x < req.Origin.X + req.Size.X; x++)
                    for (int y = req.Origin.Y; y < req.Origin.Y + req.Size.Y; y++)
                        for (int z = req.Origin.Z; z < req.Origin.Z + req.Size.Z; z++)
                            occupied.Add(new GridPos(x, y, z));
            return true;
        }

        private static int FloorDiv(int value, int divisor)
        {
            int q = value / divisor, r = value % divisor;
            return (r != 0 && ((r < 0) != (divisor < 0))) ? q - 1 : q;
        }
    }
}
