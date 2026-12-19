using System;

namespace StarGate.Proposals.G051
{
    public static class StackSplitTests
    {
        private static int failed;
        private static void Check(bool cond, string name) { if (!cond) { failed++; Console.WriteLine("FAIL: " + name); } }
        public static int Main(string[] args)
        {
            SplitConfig cfg = SplitConfig.Default;
            SplitState s0 = new SplitState(new ItemStack[] { new ItemStack("item.ore", 10, 12), ItemStack.Empty, new ItemStack("item.ore", 9, 12), new ItemStack("item.wood", 5, 10) });
            // Normal split, commit to empty, and duplicate input guards
            SplitResult r1 = StackSplit.BeginSplit(s0, 0, 4, cfg);
            Check(r1.Success && r1.State.IsSplitting && r1.State.Held.Count == 4 && r1.State.GetSlot(0).Count == 6 && r1.State.TotalCount("item.ore") == 19L, "split");
            SplitResult dupS = StackSplit.BeginSplit(r1.State, 0, 1, cfg);
            Check(!dupS.Success && dupS.Error == SplitError.AlreadyActive && ReferenceEquals(dupS.State, r1.State), "dup_split");
            SplitResult r2 = StackSplit.CommitToSlot(r1.State, 1);
            Check(r2.Success && !r2.State.IsSplitting && r2.State.GetSlot(1).Count == 4 && r2.State.TotalCount("item.ore") == 19L, "commit_empty");
            SplitResult dupC = StackSplit.CommitToSlot(r2.State, 1);
            Check(!dupC.Success && dupC.Error == SplitError.NotActive && ReferenceEquals(dupC.State, r2.State), "dup_commit");
            // Cancel and duplicate cancel
            SplitResult c1 = StackSplit.BeginSplit(s0, 0, 6, cfg); SplitResult c2 = StackSplit.Cancel(c1.State);
            Check(c2.Success && !c2.State.IsSplitting && c2.State.GetSlot(0).Count == 10 && c2.State.TotalCount("item.ore") == 19L, "cancel");
            SplitResult dupX = StackSplit.Cancel(c2.State);
            Check(!dupX.Success && dupX.Error == SplitError.NotActive && ReferenceEquals(dupX.State, c2.State), "dup_cancel");
            // Error recovery (no partial write), partial merge, full guard, cancel remainder
            SplitResult m0 = StackSplit.BeginSplit(s0, 0, 5, cfg);
            SplitResult badItem = StackSplit.CommitToSlot(m0.State, 3);
            Check(!badItem.Success && badItem.Error == SplitError.ItemMismatch && ReferenceEquals(badItem.State, m0.State), "mismatch_atomic");
            SplitResult part = StackSplit.CommitToSlot(m0.State, 2);
            Check(part.Success && part.MovedCount == 3 && part.State.IsSplitting && part.State.Held.Count == 2 && part.State.GetSlot(2).Count == 12 && part.State.TotalCount("item.ore") == 19L, "partial_merge");
            SplitResult full = StackSplit.CommitToSlot(part.State, 2);
            Check(!full.Success && full.Error == SplitError.TargetFull && ReferenceEquals(full.State, part.State), "full_atomic");
            SplitResult rec = StackSplit.Cancel(part.State);
            Check(rec.Success && !rec.State.IsSplitting && rec.State.GetSlot(0).Count == 7 && rec.State.GetSlot(2).Count == 12 && rec.State.TotalCount("item.ore") == 19L, "recover_cancel");
            // Half split, direct slot merge, and invalid boundary inputs
            SplitResult hDown = StackSplit.BeginHalfSplit(s0, 3, new SplitConfig(1, false)); SplitResult hUp = StackSplit.BeginHalfSplit(s0, 3, new SplitConfig(1, true));
            Check(hDown.Success && hDown.MovedCount == 2 && hUp.Success && hUp.MovedCount == 3, "half_round");
            SplitResult ms = StackSplit.MergeSlots(s0, 0, 2);
            Check(ms.Success && ms.MovedCount == 3 && ms.State.GetSlot(0).Count == 7 && ms.State.GetSlot(2).Count == 12 && ms.State.TotalCount("item.ore") == 19L, "merge_slots");
            Check(!StackSplit.MergeSlots(s0, 0, 0).Success && !StackSplit.BeginSplit(s0, -1, 1, cfg).Success && !StackSplit.BeginSplit(s0, 1, 1, cfg).Success && !StackSplit.BeginSplit(s0, 0, 0, cfg).Success && !StackSplit.BeginSplit(null, 0, 1, cfg).Success, "bounds");
            // Overflow guard at int.MaxValue and single-item half-split boundary
            SplitState maxS = new SplitState(new ItemStack[] { new ItemStack("item.ore", int.MaxValue, int.MaxValue), new ItemStack("item.ore", int.MaxValue, int.MaxValue), new ItemStack("item.wood", 1, 10) });
            SplitResult maxH = StackSplit.BeginHalfSplit(maxS, 0, new SplitConfig(1, true));
            Check(maxH.Success && maxH.MovedCount == 1073741824 && maxH.State.TotalCount("item.ore") == (long)int.MaxValue * 2L, "max_half");
            SplitResult maxF = StackSplit.CommitToSlot(maxH.State, 1);
            Check(!maxF.Success && maxF.Error == SplitError.TargetFull && ReferenceEquals(maxF.State, maxH.State), "max_full");
            SplitResult oneH = StackSplit.BeginHalfSplit(maxS, 2, cfg);
            Check(!oneH.Success && oneH.Error == SplitError.InvalidAmount, "one_half");
            Console.WriteLine(failed == 0 ? "PASS" : "FAILURES: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
