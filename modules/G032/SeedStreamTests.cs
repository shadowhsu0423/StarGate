using System;

namespace StarGate.Proposals.G032
{
    public static class SeedStreamTests
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                _failures++;
                Console.Error.WriteLine("FAIL: " + name);
            }
        }

        private static ulong[] SampleChunk(SeedStreamConfig cfg, SeedChannel ch, int x, int y, int z)
        {
            SeedCursor cur;
            SeedCursor next;
            ulong[] data = new ulong[4];
            Check(SeedStream.TryCreateCursor(cfg, ch, x, y, z, out cur), "create cursor");
            Check(SeedStream.TrySampleBatch(cur, 4, data, 0, out next) && next.Step == 4UL, "sample chunk");
            return data;
        }

        public static int Main()
        {
            SeedStreamConfig cfg = SeedStream.CreateDefaultConfig(20261219UL);
            ulong s1, s2, s3;
            Check(SeedStream.TryDeriveChunkSeed(cfg, SeedChannel.Terrain, 1, 2, -3, out s1), "normal chunk");
            Check(SeedStream.TryDeriveChunkSeed(cfg, SeedChannel.Terrain, 1, 2, -3, out s2) && s1 == s2, "repeat chunk");
            Check(SeedStream.TryDeriveChunkSeed(cfg, SeedChannel.Cave, 1, 2, -3, out s3) && s1 != s3, "channel split");
            double unit = SeedStream.ToUnitDouble(s1);
            Check(unit >= 0.0 && unit < 1.0, "unit double range");

            int[][] coords = new int[][] { new int[] { -2, 0, 5 }, new int[] { 0, 1, 0 }, new int[] { 7, -4, 3 }, new int[] { int.MinValue, int.MaxValue, -1 } };
            ulong[][] forward = new ulong[coords.Length][];
            for (int i = 0; i < coords.Length; i++) forward[i] = SampleChunk(cfg, SeedChannel.Resource, coords[i][0], coords[i][1], coords[i][2]);
            for (int i = coords.Length - 1; i >= 0; i--)
            {
                ulong[] rev = SampleChunk(cfg, SeedChannel.Resource, coords[i][0], coords[i][1], coords[i][2]);
                for (int j = 0; j < 4; j++) Check(forward[i][j] == rev[j], "load order consistency");
            }

            ulong c0, c31, cBad;
            Check(SeedStream.TryDeriveCellSeed(cfg, SeedChannel.Biome, 0, 0, 0, 0, 0, 0, out c0), "cell min bound");
            Check(SeedStream.TryDeriveCellSeed(cfg, SeedChannel.Biome, 0, 0, 0, 31, 31, 31, out c31) && c0 != c31, "cell max bound");
            Check(!SeedStream.TryDeriveCellSeed(cfg, SeedChannel.Biome, 0, 0, 0, 32, 0, 0, out cBad) && cBad == 0UL, "cell out of bound");
            Check(!SeedStream.TryDeriveChunkSeed(new SeedStreamConfig(1UL, 0, 0UL), SeedChannel.Terrain, 0, 0, 0, out cBad), "invalid chunk size");
            Check(!SeedStream.TryDeriveChunkSeed(cfg, (SeedChannel)99, 0, 0, 0, out cBad), "invalid channel");

            SeedCursor cur, next;
            Check(SeedStream.TryCreateCursor(cfg, SeedChannel.Feature, 3, 1, -2, out cur), "recovery cursor");
            ulong[] buf = new ulong[] { 11UL, 22UL, 33UL };
            Check(!SeedStream.TrySampleBatch(cur, 4, buf, 0, out next) && next.Step == cur.Step && buf[0] == 11UL && buf[1] == 22UL && buf[2] == 33UL, "no partial write on bounds");
            Check(!SeedStream.TrySampleBatch(cur, 1, buf, int.MaxValue, out next) && next.Step == cur.Step, "no int overflow");
            Check(!SeedStream.TrySampleBatch(cur, -1, buf, 0, out next) && !SeedStream.TrySampleBatch(cur, 1, null, 0, out next), "invalid args");
            Check(SeedStream.TrySampleBatch(cur, 0, buf, 0, out next) && next.Step == cur.Step && buf[0] == 11UL, "zero count noop");
            Check(SeedStream.TrySampleBatch(cur, 2, buf, 1, out next) && next.Step == 2UL && buf[0] == 11UL && buf[1] == SeedStream.Mix64(cur.BaseSeed), "error recovery write");

            SeedCursor edge = new SeedCursor(s1, ulong.MaxValue - 1UL);
            ulong[] edgeBuf = new ulong[] { 77UL, 88UL };
            Check(!SeedStream.TrySampleBatch(edge, 2, edgeBuf, 0, out next) && next.Step == edge.Step && edgeBuf[0] == 77UL, "no step overflow");
            Check(SeedStream.TrySampleBatch(edge, 1, edgeBuf, 0, out next) && next.Step == ulong.MaxValue && edgeBuf[1] == 88UL, "edge step ok");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
