using System;

namespace StarGate.Proposals.G026
{
    public static class ChunkBudgetTests
    {
        private static int _failures;
        private static void Assert(bool cond, string name)
        {
            if (!cond) { _failures++; Console.Error.WriteLine("FAIL: " + name); }
        }
        private static void AssertThrows(Action action, string name)
        {
            try { action(); Assert(false, name); }
            catch (ArgumentOutOfRangeException) { }
        }

        public static int Main()
        {
            AssertThrows(delegate { new ChunkBudget(0, 32); }, "CtorZeroBudget");
            AssertThrows(delegate { new ChunkBudget(100, 0); }, "CtorZeroCells");
            ChunkCoord anchor = new ChunkCoord(0, 0, 0);
            ChunkCoord near = new ChunkCoord(1, 0, 0);
            ChunkCoord mid = new ChunkCoord(3, 0, 0);
            ChunkCoord far = new ChunkCoord(10, 2, 0);
            ChunkCoord extra = new ChunkCoord(0, 1, 0);
            ChunkBudget b = new ChunkBudget(100, 32);
            Assert(b.TryLoad(near, 40, anchor, false).Ok, "LoadNear");
            Assert(b.TryLoad(far, 40, anchor, true).Ok, "LoadFarDirty");
            Assert(b.TryLoad(mid, 20, anchor, false).Ok, "LoadMidClean");
            Assert(b.TryLoad(near, 40, anchor, false).Error == BudgetError.AlreadyLoaded, "DupLoad");
            Assert(b.TryLoad(extra, 0, anchor, false).Error == BudgetError.InvalidSize, "ZeroSize");
            Assert(b.TryLoad(extra, 101, anchor, false).Error == BudgetError.ExceedsMaxBudget, "OverMax");
            Assert(b.UsedBytes == 100 && b.LoadedCount == 3, "NoMutateOnInvalid");
            BudgetResult r1 = b.TryLoad(extra, 20, anchor, true);
            Assert(r1.Ok && r1.Evicted.Length == 1 && r1.Evicted[0].Equals(mid), "EvictFarCleanProtectDirty");
            Assert(b.Contains(far) && b.Contains(near) && !b.Contains(mid) && b.UsedBytes == 100, "StateAfterEvict");
            ChunkCoord big = new ChunkCoord(0, 0, 1);
            BudgetResult r2 = b.TryLoad(big, 50, anchor, false);
            Assert(r2.Error == BudgetError.DirtyProtected && b.Contains(near) && b.UsedBytes == 100, "NoPartialWrite");
            Assert(b.SetDirty(far, false) == BudgetError.None && b.SetDirty(far, false) == BudgetError.None, "SaveFarIdempotent");
            BudgetResult r3 = b.TryLoad(big, 50, anchor, false);
            Assert(r3.Ok && r3.Evicted.Length == 2 && r3.Evicted[0].Equals(far) && r3.Evicted[1].Equals(near), "RecoverEvictOrder");
            Assert(b.UsedBytes == 70 && b.LoadedCount == 2, "StateAfterRecover");
            Assert(b.TryUnload(extra, false) == BudgetError.DirtyProtected, "UnloadDirtyBlocked");
            Assert(b.TryUnload(mid, false) == BudgetError.NotFound, "UnloadMissing");
            Assert(b.TryUnload(extra, true) == BudgetError.None && b.UsedBytes == 50, "UnloadForce");
            ChunkBudget maxB = new ChunkBudget(long.MaxValue, 32);
            ChunkCoord minC = new ChunkCoord(int.MinValue, 0, int.MinValue);
            ChunkCoord maxC = new ChunkCoord(int.MaxValue, 0, int.MaxValue);
            Assert(ChunkCoord.DistanceSquared(minC, maxC) > 0m && maxB.TryLoad(minC, long.MaxValue, maxC, false).Ok, "MaxLongLoad");
            BudgetResult r4 = maxB.TryLoad(maxC, long.MaxValue, maxC, false);
            Assert(r4.Ok && r4.Evicted.Length == 1 && r4.Evicted[0].Equals(minC) && maxB.UsedBytes == long.MaxValue, "NoOverflowEvict");
            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
