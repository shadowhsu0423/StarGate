using System;

namespace StarGate.Proposals.G037
{
    public static class SupportHintTests
    {
        private static void Check(bool cond, string name) { if (!cond) throw new InvalidOperationException("Failed: " + name); }

        public static int Main()
        {
            string err;
            var t = new SupportHintTracker(new SupportConfig(0, 1, 10, 80));
            Check(t.Evaluate().Status == SupportStatus.Ok && t.BlockCount == 0, "empty");
            Check(t.TryPlace(new BlockPos(0, 0, 0), 4, out err) && t.Evaluate().Status == SupportStatus.Ok, "grounded_ok");
            Check(t.TryPlace(new BlockPos(1, 0, 0), 4, out err), "second_anchor");
            Check(t.TryRemove(new BlockPos(1, 0, 0)) && !t.TryRemove(new BlockPos(1, 0, 0)), "remove_repeat");
            Check(t.TryPlace(new BlockPos(1, 1, 0), 4, out err) && t.Evaluate().Status == SupportStatus.Isolated, "floating");
            Check(t.TryPlace(new BlockPos(0, 1, 0), 3, out err) && t.Evaluate().Status == SupportStatus.Overloaded, "bridge_overload");
            Check(t.TryRemove(new BlockPos(1, 1, 0)) && t.TryPlace(new BlockPos(1, 1, 0), 1, out err), "recover_near");
            Check(t.Evaluate().Status == SupportStatus.NearLimit && t.Evaluate().HintKey == "hint.support.near_limit", "near_limit");
            Check(t.TryPlace(new BlockPos(2, 1, 0), 1, out err) && t.Evaluate().Status == SupportStatus.Isolated, "over_reach");
            Check(t.TryRemove(new BlockPos(2, 1, 0)) && t.Evaluate().Status == SupportStatus.NearLimit, "recover_reach");
            Check(!t.TryPlace(new BlockPos(0, 0, 0), 1, out err) && err == "error.duplicate_pos" && t.BlockCount == 3, "dup_place");
            var badPos = new[] { new BlockPos(5, 0, 0), new BlockPos(6, 0, 0) };
            Check(!t.TryApplyBatch(badPos, new[] { 2, 0 }, out err) && err == "error.invalid_weight" && t.BlockCount == 3, "no_partial_weight");
            var dupPos = new[] { new BlockPos(5, 0, 0), new BlockPos(5, 0, 0) };
            Check(!t.TryApplyBatch(dupPos, new[] { 2, 2 }, out err) && err == "error.duplicate_pos" && t.BlockCount == 3, "no_partial_dup");
            Check(t.TryApplyBatch(badPos, new[] { 2, 2 }, out err) && t.BlockCount == 5 && t.Evaluate().Status == SupportStatus.Ok, "recover_batch");
            var big = new SupportHintTracker(new SupportConfig(0, 0, int.MaxValue, 100));
            Check(big.TryPlace(new BlockPos(int.MaxValue, 0, 0), int.MaxValue, out err) && big.TryPlace(new BlockPos(int.MaxValue, 1, 0), int.MaxValue, out err), "max_coords_weight");
            var r = big.Evaluate();
            Check(r.Status == SupportStatus.Overloaded && r.TotalLoad == (long)int.MaxValue * 2L && r.Capacity == int.MaxValue, "no_overflow");
            bool threw = false;
            try { new SupportConfig(0, -1, 10, 80); } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "invalid_config");
            Console.WriteLine("G037 SupportHintTests: PASS");
            return 0;
        }
    }
}
