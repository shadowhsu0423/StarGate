using System;

namespace StarGate.Proposals.G073
{
    public static class ByproductTests
    {
        private static int failed;

        private static void Check(bool cond, string name)
        {
            if (!cond) { failed++; Console.Error.WriteLine("FAIL: " + name); }
        }

        private static bool SameState(FactoryState a, FactoryState b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.InputCount == b.InputCount && a.Energy == b.Energy &&
                a.MainOutputCount == b.MainOutputCount && a.MainCapacity == b.MainCapacity &&
                a.ByproductCount == b.ByproductCount && a.ByproductCapacity == b.ByproductCapacity &&
                a.LastRequestId == b.LastRequestId;
        }

        private static void CheckFail(FactoryState s, ByproductRecipe r, int batch, long id, CraftStatus exp, string name)
        {
            CraftResult res = ByproductProcessor.TryProcess(s, r, batch, id);
            Check(res.Status == exp && SameState(res.NextState, s), name);
        }

        public static int Main()
        {
            ByproductRecipe rec = new ByproductRecipe("item.ore", 3, 5, "item.ingot", 2, "item.slag", 2);
            FactoryState s0 = new FactoryState(12, 25, 0, 10, 0, 4, 0);
            CraftResult r1 = ByproductProcessor.TryProcess(s0, rec, 2, 101);
            Check(r1.Status == CraftStatus.Success && r1.NextState.InputCount == 6 &&
                r1.NextState.Energy == 15 && r1.NextState.MainOutputCount == 4 &&
                r1.NextState.ByproductCount == 4 && r1.NextState.LastRequestId == 101, "NormalExactByproductCap");

            CheckFail(r1.NextState, rec, 1, 101, CraftStatus.DuplicateRequest, "DuplicateInput");
            CheckFail(r1.NextState, rec, 1, 102, CraftStatus.ByproductStorageFull, "ByproductFullNoConsume");

            FactoryState drained = r1.NextState.DrainByproduct(2);
            CraftResult recov = ByproductProcessor.TryProcess(drained, rec, 1, 102);
            Check(recov.Status == CraftStatus.Success && recov.NextState.InputCount == 3 &&
                recov.NextState.Energy == 10 && recov.NextState.MainOutputCount == 6 &&
                recov.NextState.ByproductCount == 4 && recov.NextState.LastRequestId == 102, "ErrorRecoverySameId");

            CheckFail(s0, rec, int.MaxValue, 103, CraftStatus.Overflow, "MultiplyOverflow");
            CheckFail(new FactoryState(10, 10, int.MaxValue - 1, int.MaxValue, 0, 10, 0), rec, 1, 104, CraftStatus.Overflow, "AddOverflow");
            CheckFail(s0, rec, 0, 105, CraftStatus.InvalidRequest, "ZeroBatch");
            CheckFail(s0, rec, 1, 0, CraftStatus.InvalidRequest, "ZeroRequestId");
            CheckFail(null, rec, 1, 106, CraftStatus.InvalidState, "NullState");
            CheckFail(s0, null, 1, 107, CraftStatus.InvalidRecipe, "NullRecipe");
            CheckFail(new FactoryState(2, 20, 0, 10, 0, 10, 0), rec, 1, 108, CraftStatus.InsufficientMaterial, "ShortMaterial");
            CheckFail(new FactoryState(10, 4, 0, 10, 0, 10, 0), rec, 1, 109, CraftStatus.InsufficientEnergy, "ShortEnergy");
            CheckFail(new FactoryState(10, 20, 9, 10, 0, 10, 0), rec, 1, 110, CraftStatus.MainStorageFull, "MainFull");

            Console.WriteLine(failed == 0 ? "ALL PASSED" : "FAILED: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
