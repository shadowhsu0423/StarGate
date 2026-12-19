using System;

namespace StarGate.Proposals.G029
{
    public static class BorderHaloTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.Error.WriteLine("FAIL: " + name); } }
        private static int Encode(int cx, int cy, int cz, int lx, int ly, int lz)
        {
            return ((cx * 73856093) ^ (cy * 19349663) ^ (cz * 83492791)) + lx + (ly << 6) + (lz << 12);
        }

        private static int[] MakeChunk(int cx, int cy, int cz, int size)
        {
            int[] data = new int[size * size * size];
            for (int y = 0; y < size; y++)
                for (int z = 0; z < size; z++)
                    for (int x = 0; x < size; x++)
                        data[BorderHaloCache.ChunkIndex(x, y, z, size)] = Encode(cx, cy, cz, x, y, z);
            return data;
        }

        public static int Main()
        {
            int c, l;
            BorderHaloCache.FloorDivMod(-1, 32, out c, out l); Check(c == -1 && l == 31, "neg_-1");
            BorderHaloCache.FloorDivMod(-32, 32, out c, out l); Check(c == -1 && l == 0, "neg_-32");
            BorderHaloCache.FloorDivMod(-33, 32, out c, out l); Check(c == -2 && l == 31, "neg_-33");
            BorderHaloCache.FloorDivMod(int.MinValue, 32, out c, out l); Check(c == -67108864 && l == 0, "min_int");

            BorderHaloCache cache = new BorderHaloCache(BorderHaloCache.DefaultChunkSize, BorderHaloCache.DefaultHalo, -999);
            Check(cache.SampleLocal(0, 0, 0).Status == SampleStatus.NotInitialized, "uninit");

            ChunkProvider withMissing = delegate(int cx, int cy, int cz) { return (cx == 0 && cy == 0 && cz == -1) ? null : MakeChunk(cx, cy, cz, 32); };
            HaloError err;
            Check(cache.TryRebuild(-1, 0, -1, withMissing, out err) && err == HaloError.None, "rebuild_ok");
            Check(cache.MissingNeighbors == 1, "missing_count");
            SampleResult sNeg = cache.SampleWorld(-33, 0, -33);
            Check(sNeg.Status == SampleStatus.Ok && sNeg.Value == Encode(-2, 0, -2, 31, 0, 31), "cross_neg");
            SampleResult sMiss = cache.SampleWorld(0, 0, -1);
            Check(sMiss.Status == SampleStatus.MissingNeighbor && sMiss.Value == -999, "missing_neighbor");
            Check(cache.SampleWorld(int.MinValue, 0, 0).Status == SampleStatus.OutOfRange, "world_oob_min");
            Check(cache.SampleLocal(33, 0, 0).Status == SampleStatus.OutOfRange, "local_oob");

            Check(cache.TryRebuild(-1, 0, -1, withMissing, out err) && cache.SampleWorld(-33, 0, -33).Value == sNeg.Value, "duplicate");
            Check(!cache.TryRebuild(0, 0, 0, null, out err) && err == HaloError.NullProvider, "null_provider");
            Check(!cache.TryRebuild(int.MinValue, 0, 0, withMissing, out err) && err == HaloError.CoordinateOverflow, "overflow");
            ChunkProvider badHalfway = delegate(int cx, int cy, int cz) { return (cx == 1 && cy == 1 && cz == 1) ? new int[3] : MakeChunk(cx, cy, cz, 32); };
            Check(!cache.TryRebuild(0, 0, 0, badHalfway, out err) && err == HaloError.InvalidChunkLength, "bad_len");
            Check(cache.OriginX == -1 && cache.SampleWorld(-33, 0, -33).Value == sNeg.Value, "no_partial_write");

            Check(cache.TryRebuild(2, 0, 0, withMissing, out err) && cache.OriginX == 2 && cache.MissingNeighbors == 0, "recover");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
