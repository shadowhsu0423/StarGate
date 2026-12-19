using System;

namespace StarGate.Proposals.G035
{
    public static class ResourceVeinTests
    {
        private static void Check(bool cond, string msg) { if (!cond) throw new Exception("FAIL: " + msg); }
        private static bool Throws(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }

        public static int Main()
        {
            string[] keys = new string[] { "item.ore.iron", "item.ore.copper" };
            Check(Throws(delegate { new VeinConfig(1, 0, 50, 1, 2, 0, 10, 10, keys); }), "chunkSize=0");
            Check(Throws(delegate { new VeinConfig(1, 32, 101, 1, 2, 0, 10, 10, keys); }), "chance>100");
            Check(Throws(delegate { new VeinConfig(1, 32, 50, 5, 3, 0, 10, 10, keys); }), "minR>maxR");
            Check(Throws(delegate { new VeinConfig(1, 32, 50, 1, 33, 0, 10, 10, keys); }), "maxR>chunk");
            Check(VeinGenerator.FloorDiv(-1, 32) == -1 && VeinGenerator.FloorDiv(-32, 32) == -1 && VeinGenerator.FloorDiv(-33, 32) == -2, "floorDiv neg");
            Check(VeinGenerator.FloorDiv(int.MinValue, 32) == -67108864L, "floorDiv min");

            VeinConfig cfg = new VeinConfig(20261219, 32, 100, 32, 32, 0, 0, 100, keys);
            bool foundShared = false;
            int sharedZ = 0;
            VeinSample left = new VeinSample(), right = new VeinSample();
            for (int z = -128; z <= 128; z++)
            {
                VeinSample a = VeinGenerator.Sample(cfg, 31, 0, z);
                VeinSample b = VeinGenerator.Sample(cfg, 32, 0, z);
                if (a.HasVein && b.HasVein && a.VeinId == b.VeinId) { foundShared = true; sharedZ = z; left = a; right = b; break; }
            }
            Check(foundShared && left.ResourceKey == right.ResourceKey && left.InitialYield == 100, "cross-chunk");

            VeinLedger ledger = new VeinLedger(cfg);
            int ext, rem;
            Check(ledger.TryExtract(31, 0, sharedZ, 60, 1, out ext, out rem) == ExtractStatus.Ok && ext == 60 && rem == 40, "extract1");
            Check(ledger.GetRemaining(32, 0, sharedZ) == 40, "shared remaining");
            Check(ledger.TryExtract(32, 0, sharedZ, 60, 1, out ext, out rem) == ExtractStatus.Duplicate && ext == 0 && rem == 40, "duplicate");
            Check(ledger.TryExtract(32, 0, sharedZ, 0, 2, out ext, out rem) == ExtractStatus.InvalidRequest && ledger.GetRemaining(32, 0, sharedZ) == 40, "invalid0");
            Check(ledger.TryExtract(32, 0, sharedZ, -5, 2, out ext, out rem) == ExtractStatus.InvalidRequest && ledger.GetRemaining(32, 0, sharedZ) == 40, "invalidNeg");
            Check(ledger.TryExtract(32, 0, sharedZ, 50, 2, out ext, out rem) == ExtractStatus.Ok && ext == 40 && rem == 0, "recover+clamp");
            Check(ledger.TryExtract(31, 0, sharedZ, 10, 3, out ext, out rem) == ExtractStatus.Depleted && ext == 0 && rem == 0, "depleted");

            VeinConfig emptyCfg = new VeinConfig(1, 32, 0, 1, 4, int.MinValue, int.MaxValue, int.MaxValue, keys);
            Check(new VeinLedger(emptyCfg).TryExtract(int.MaxValue, int.MinValue, int.MinValue, 1, 1, out ext, out rem) == ExtractStatus.NoVein, "empty+extreme");
            VeinConfig extremeCfg = new VeinConfig(7, 32, 100, 4, 16, int.MinValue, int.MaxValue, int.MaxValue, keys);
            VeinSample e1 = VeinGenerator.Sample(extremeCfg, int.MaxValue, int.MaxValue, int.MinValue);
            VeinSample e2 = VeinGenerator.Sample(extremeCfg, int.MaxValue, int.MaxValue, int.MinValue);
            Check(e1.HasVein == e2.HasVein && e1.VeinId == e2.VeinId, "extreme deterministic");
            Console.WriteLine("PASS G035");
            return 0;
        }
    }
}
