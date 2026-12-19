using System;

namespace StarGate.Proposals.G064
{
    public static class MapFogTests
    {
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            FogConfig bad = FogConfig.Default();
            bad.TradeIntelPrecision = bad.ExploredPrecision;
            MapFogState s;
            Assert(MapFogState.TryCreate(bad, out s) == FogStatus.InvalidConfig && s == null, "bad precision");
            bad = FogConfig.Default(); bad.ChunkSize = int.MaxValue;
            Assert(MapFogState.TryCreate(bad, out s) == FogStatus.InvalidConfig, "resolution overflow");
            bad = FogConfig.Default(); bad.MaxAbsChunkCoord = int.MaxValue;
            Assert(MapFogState.TryCreate(bad, out s) == FogStatus.InvalidConfig, "bounds overflow");

            Assert(MapFogState.TryCreate(FogConfig.Default(), out s) == FogStatus.Ok && s != null, "create default");
            int cx, cz;
            Assert(s.TryWorldToChunk(-1, 31, out cx, out cz) == FogStatus.Ok && cx == -1 && cz == 0, "neg boundary");
            Assert(s.TryWorldToChunk(-33, 32, out cx, out cz) == FogStatus.Ok && cx == -2 && cz == 1, "chunk step");
            Assert(s.TryWorldToChunk(int.MinValue, int.MaxValue, out cx, out cz) == FogStatus.OutOfBounds, "min/max no overflow");

            FogSample q = s.QueryChunk(0, 0);
            Assert(q.Visibility == FogVisibility.Unexplored && q.Precision == 0 && q.ResolutionCells == 0, "initial fog");
            bool ch;
            Assert(s.TryApplyTradeIntel(1, 1, out ch) == FogStatus.Ok && ch && s.KnownChunkCount == 4, "trade intel 2x2");
            FogSample ti = s.QueryChunk(0, 0);
            Assert(ti.Visibility == FogVisibility.TradeIntel && ti.Precision == 35 && ti.ResolutionCells == 64, "trade precision");
            Assert(s.TryApplyTradeIntel(1, 1, out ch) == FogStatus.Ok && !ch && s.KnownChunkCount == 4, "dup trade intel");

            Assert(s.TryExploreChunk(0, 0, out ch) == FogStatus.Ok && ch && s.KnownChunkCount == 4, "explore upgrade");
            FogSample ex = s.QueryChunk(0, 0);
            Assert(ex.Visibility == FogVisibility.Explored && ex.Precision > ti.Precision && ex.ResolutionCells < ti.ResolutionCells, "higher precision");
            Assert(s.TryExploreChunk(0, 0, out ch) == FogStatus.Ok && !ch, "dup explore");
            Assert(s.TryApplyTradeIntel(0, 0, out ch) == FogStatus.Ok && !ch && s.QueryChunk(0, 0).Visibility == FogVisibility.Explored, "no downgrade");

            int n;
            FogRequest[] badBatch = new FogRequest[] { new FogRequest(5, 5, FogVisibility.Explored), new FogRequest(1000001, 0, FogVisibility.Explored) };
            Assert(s.TryApplyBatch(badBatch, out n) == FogStatus.OutOfBounds && n == 0 && s.KnownChunkCount == 4, "atomic oob");
            Assert(s.QueryChunk(5, 5).Visibility == FogVisibility.Unexplored, "no partial write oob");
            FogRequest[] badKind = new FogRequest[] { new FogRequest(5, 5, FogVisibility.Explored), new FogRequest(6, 6, FogVisibility.Unexplored) };
            Assert(s.TryApplyBatch(badKind, out n) == FogStatus.InvalidInput && s.QueryChunk(5, 5).Visibility == FogVisibility.Unexplored, "atomic kind");
            Assert(s.TryApplyBatch(null, out n) == FogStatus.InvalidInput && s.TryExploreChunk(5, 5, out ch) == FogStatus.Ok && ch, "recover after error");

            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
