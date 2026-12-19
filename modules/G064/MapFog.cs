using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G064
{
    public enum FogVisibility { Unexplored = 0, TradeIntel = 1, Explored = 2 }
    public enum FogStatus { Ok = 0, InvalidConfig = 1, InvalidInput = 2, OutOfBounds = 3 }
    public struct FogSample { public FogVisibility Visibility; public int Precision, ResolutionCells; }

    public struct FogConfig
    {
        public int ChunkSize, ExploredPrecision, TradeIntelPrecision, TradeIntelBlockChunks, MaxAbsChunkCoord;

        public static FogConfig Default()
        {
            FogConfig c;
            c.ChunkSize = 32; c.ExploredPrecision = 100; c.TradeIntelPrecision = 35;
            c.TradeIntelBlockChunks = 2; c.MaxAbsChunkCoord = 1000000;
            return c;
        }

        public bool IsValid()
        {
            if (ChunkSize <= 0 || TradeIntelBlockChunks <= 0 || TradeIntelBlockChunks > 16 || MaxAbsChunkCoord < 0) return false;
            if (ExploredPrecision <= 1 || ExploredPrecision > 100) return false;
            if (TradeIntelPrecision <= 0 || TradeIntelPrecision >= ExploredPrecision) return false;
            if ((long)ChunkSize * TradeIntelBlockChunks > int.MaxValue) return false;
            return (long)MaxAbsChunkCoord + TradeIntelBlockChunks <= int.MaxValue;
        }
    }

    public struct FogRequest
    {
        public int ChunkX, ChunkZ;
        public FogVisibility Kind;
        public FogRequest(int chunkX, int chunkZ, FogVisibility kind) { ChunkX = chunkX; ChunkZ = chunkZ; Kind = kind; }
    }

    public sealed class MapFogState
    {
        private readonly FogConfig _cfg;
        private readonly Dictionary<long, FogVisibility> _cells;

        private MapFogState(FogConfig config) { _cfg = config; _cells = new Dictionary<long, FogVisibility>(); }
        public FogConfig Config { get { return _cfg; } }
        public int KnownChunkCount { get { return _cells.Count; } }

        public static FogStatus TryCreate(FogConfig config, out MapFogState state)
        {
            if (!config.IsValid()) { state = null; return FogStatus.InvalidConfig; }
            state = new MapFogState(config);
            return FogStatus.Ok;
        }

        public FogStatus TryWorldToChunk(int worldX, int worldZ, out int chunkX, out int chunkZ)
        {
            long cx = FloorDiv(worldX, _cfg.ChunkSize);
            long cz = FloorDiv(worldZ, _cfg.ChunkSize);
            if (!InBounds(cx, cz)) { chunkX = 0; chunkZ = 0; return FogStatus.OutOfBounds; }
            chunkX = (int)cx; chunkZ = (int)cz;
            return FogStatus.Ok;
        }

        public FogSample QueryChunk(int chunkX, int chunkZ)
        {
            FogVisibility v;
            if (!_cells.TryGetValue(Pack(chunkX, chunkZ), out v)) v = FogVisibility.Unexplored;
            FogSample s;
            s.Visibility = v;
            s.Precision = v == FogVisibility.Explored ? _cfg.ExploredPrecision : (v == FogVisibility.TradeIntel ? _cfg.TradeIntelPrecision : 0);
            s.ResolutionCells = v == FogVisibility.Explored ? 1 : (v == FogVisibility.TradeIntel ? _cfg.ChunkSize * _cfg.TradeIntelBlockChunks : 0);
            return s;
        }

        public FogStatus TryExploreChunk(int chunkX, int chunkZ, out bool changed)
        { int n; FogStatus st = TryApplyBatch(new FogRequest[] { new FogRequest(chunkX, chunkZ, FogVisibility.Explored) }, out n); changed = n > 0; return st; }

        public FogStatus TryApplyTradeIntel(int chunkX, int chunkZ, out bool changed)
        { int n; FogStatus st = TryApplyBatch(new FogRequest[] { new FogRequest(chunkX, chunkZ, FogVisibility.TradeIntel) }, out n); changed = n > 0; return st; }

        public FogStatus TryApplyBatch(FogRequest[] requests, out int changedCount)
        {
            changedCount = 0;
            if (requests == null || requests.Length == 0) return FogStatus.InvalidInput;
            Dictionary<long, FogVisibility> staged = new Dictionary<long, FogVisibility>();
            for (int i = 0; i < requests.Length; i++)
            {
                FogRequest r = requests[i];
                if (r.Kind != FogVisibility.Explored && r.Kind != FogVisibility.TradeIntel) return FogStatus.InvalidInput;
                if (!InBounds(r.ChunkX, r.ChunkZ)) return FogStatus.OutOfBounds;
                if (r.Kind == FogVisibility.Explored) Stage(staged, Pack(r.ChunkX, r.ChunkZ), FogVisibility.Explored);
                else
                {
                    long b = _cfg.TradeIntelBlockChunks;
                    long bx = FloorDiv(r.ChunkX, b) * b;
                    long bz = FloorDiv(r.ChunkZ, b) * b;
                    if (!InBounds(bx, bz) || !InBounds(bx + b - 1, bz + b - 1)) return FogStatus.OutOfBounds;
                    for (long dx = 0; dx < b; dx++)
                        for (long dz = 0; dz < b; dz++)
                            Stage(staged, Pack((int)(bx + dx), (int)(bz + dz)), FogVisibility.TradeIntel);
                }
            }
            foreach (KeyValuePair<long, FogVisibility> kv in staged)
            {
                FogVisibility cur;
                if (!_cells.TryGetValue(kv.Key, out cur) || kv.Value > cur) { _cells[kv.Key] = kv.Value; changedCount++; }
            }
            return FogStatus.Ok;
        }

        private bool InBounds(long cx, long cz) { long m = _cfg.MaxAbsChunkCoord; return cx >= -m && cx <= m && cz >= -m && cz <= m; }
        private static void Stage(Dictionary<long, FogVisibility> map, long key, FogVisibility vis) { FogVisibility cur; if (!map.TryGetValue(key, out cur) || vis > cur) map[key] = vis; }
        private static long FloorDiv(long value, long divisor) { return value >= 0 ? value / divisor : -((-value + divisor - 1) / divisor); }
        private static long Pack(int x, int z) { return (((long)x) << 32) | (uint)z; }
    }
}
