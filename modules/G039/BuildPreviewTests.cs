using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G039
{
    public static class BuildPreviewTests
    {
        private static int failures;
        private static void Check(bool cond, string name) { if (!cond) { failures++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            BuildPreviewMachine m = new BuildPreviewMachine(PreviewConfig.CreateDefault());
            Dictionary<string, int> inv = new Dictionary<string, int> { { "item.ore", 10 }, { "item.wood", 4 } };
            Dictionary<string, int> cost = new Dictionary<string, int> { { "item.ore", 4 }, { "item.wood", 2 } };
            HashSet<GridPos> occ = new HashSet<GridPos> { new GridPos(5, 0, 5) };
            GridPos pSize = new GridPos(1, 2, 1);

            // 1. Normal + negative chunk floor div + duplicate Update
            BuildRequest okReq = new BuildRequest(new GridPos(-1, 0, -33), new GridPos(2, 1, 1), new GridPos(10, 0, 10), pSize, 2, cost);
            PreviewResult r1 = m.Update(okReq, inv, occ);
            PreviewResult r2 = m.Update(okReq, inv, occ);
            Check(r1.CanPlace && r2.CanPlace && r1.ChunkX == -1 && r1.ChunkZ == -2 && inv["item.ore"] == 10 && occ.Count == 1, "normal_and_dup_update");
            Check(m.TryCommit(okReq, inv, occ) && inv["item.ore"] == 2 && inv["item.wood"] == 0 && occ.Count == 3, "commit_normal");

            // 2. Duplicate TryCommit must fail with Collision and not deduct again
            inv["item.ore"] = 10; inv["item.wood"] = 10;
            Check(!m.TryCommit(okReq, inv, occ) && m.Current.Flags == PreviewFlags.Collision && inv["item.ore"] == 10 && occ.Count == 3, "dup_commit");

            // 3. Combined InsufficientMaterial | Collision | PlayerOverlap, no partial write
            inv["item.ore"] = 1;
            BuildRequest badReq = new BuildRequest(new GridPos(5, 0, 5), new GridPos(1, 1, 1), new GridPos(5, 0, 5), pSize, 1, cost);
            PreviewFlags expected = PreviewFlags.InsufficientMaterial | PreviewFlags.Collision | PreviewFlags.PlayerOverlap;
            Check(!m.TryCommit(badReq, inv, occ) && m.Current.Flags == expected && m.Current.MissingItemKey == "item.ore" && m.Current.MissingAmount == 3, "combined_blocks");
            Check(inv["item.ore"] == 1 && inv["item.wood"] == 10 && occ.Count == 3, "no_partial_write");

            // 4. Error recovery after fixing materials, collision, and player overlap
            inv["item.ore"] = 5;
            BuildRequest recReq = new BuildRequest(new GridPos(6, 0, 5), new GridPos(1, 1, 1), new GridPos(0, 0, 0), pSize, 1, cost);
            Check(m.TryCommit(recReq, inv, occ) && m.Current.CanPlace && inv["item.ore"] == 1 && inv["item.wood"] == 8 && occ.Count == 4, "error_recovery");

            // 5. Overflow & boundary checks (cost*batch, int.MaxValue coord, Y bounds, invalid size)
            Dictionary<string, int> hugeCost = new Dictionary<string, int> { { "item.ore", int.MaxValue } };
            BuildRequest ovCost = new BuildRequest(new GridPos(0, 0, 0), new GridPos(1, 1, 1), new GridPos(9, 0, 9), pSize, 2, hugeCost);
            PreviewResult ovRes = m.Update(ovCost, inv, occ);
            Check(ovRes.Flags == PreviewFlags.InsufficientMaterial && ovRes.MissingAmount == (long)int.MaxValue * 2 - 1, "cost_overflow_safe");
            Check(m.Update(new BuildRequest(new GridPos(int.MaxValue, 0, 0), new GridPos(1, 1, 1), new GridPos(0, 0, 0), pSize, 1, cost), inv, occ).Flags == PreviewFlags.InvalidInput, "coord_overflow");
            Check(m.Update(new BuildRequest(new GridPos(0, -1, 0), new GridPos(1, 1, 1), new GridPos(9, 0, 9), pSize, 1, cost), inv, occ).Flags == PreviewFlags.InvalidInput, "y_min_bound");
            Check(m.Update(new BuildRequest(new GridPos(0, 256, 0), new GridPos(1, 1, 1), new GridPos(9, 0, 9), pSize, 1, cost), inv, occ).Flags == PreviewFlags.InvalidInput, "y_max_bound");
            Check(m.Update(new BuildRequest(new GridPos(0, 0, 0), new GridPos(0, 1, 1), new GridPos(9, 0, 9), pSize, 1, cost), inv, occ).Flags == PreviewFlags.InvalidInput, "zero_size");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
