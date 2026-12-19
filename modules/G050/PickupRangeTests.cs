using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G050
{
    public static class PickupRangeTests
    {
        private static int failures;

        private static void Check(bool cond, string name)
        {
            if (!cond) { failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        private static PickupWorldState MakeState(params WorldItem[] items)
        {
            var dict = new Dictionary<int, WorldItem>();
            for (int i = 0; i < items.Length; i++) dict[items[i].ItemId] = items[i];
            return new PickupWorldState(dict, new Dictionary<string, List<ItemStack>>(), new HashSet<string>());
        }

        private static PickupOutcome Find(List<PickupOutcome> list, string reqId)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].RequestId == reqId) return list[i];
            return null;
        }

        public static int Main(string[] args)
        {
            var cfg = new PickupConfig(3.0, 2, 10);
            var s0 = MakeState(new WorldItem(1, new ItemStack("item.ore", 6), new Vec3(3.0, 0.0, 0.0), false));
            var r1 = PickupRange.ResolveBatch(s0, new[] { new PickupRequest("r1", "p1", 1, new Vec3(0.0, 0.0, 0.0), 1) }, null, cfg);
            Check(r1.Outcomes[0].Status == PickupStatus.Success && r1.NextState.Items[1].Claimed && !s0.Items[1].Claimed, "BoundaryRangeAndImmutable");
            var rDup = PickupRange.ResolveBatch(r1.NextState, new[] { new PickupRequest("r1", "p1", 1, new Vec3(0.0, 0.0, 0.0), 2) }, null, cfg);
            Check(rDup.Outcomes[0].Status == PickupStatus.DuplicateRequest && rDup.NextState.Inventories["p1"][0].Count == 6, "DuplicateInput");

            var sOcc = MakeState(new WorldItem(2, new ItemStack("item.ore", 4), new Vec3(2.0, 1.0, 0.0), false));
            var wall = new[] { new Aabb(new Vec3(0.8, 0.0, -1.0), new Vec3(1.2, 2.5, 1.0)) };
            var rOcc = PickupRange.ResolveBatch(sOcc, new[] { new PickupRequest("r2", "p1", 2, new Vec3(0.0, 1.0, 0.0), 1) }, wall, cfg);
            Check(rOcc.Outcomes[0].Status == PickupStatus.Occluded && !rOcc.NextState.Items[2].Claimed, "OcclusionBlocks");
            var rRec = PickupRange.ResolveBatch(rOcc.NextState, new[] { new PickupRequest("r3", "p1", 2, new Vec3(1.5, 1.0, 0.0), 2) }, wall, cfg);
            Check(rRec.Outcomes[0].Status == PickupStatus.Success && rRec.NextState.Inventories["p1"][0].Count == 4, "ErrorRecoveryAfterOcclusion");

            var sCap = MakeState(new WorldItem(3, new ItemStack("item.ore", 5), new Vec3(1.0, 0.0, 0.0), false));
            sCap.Inventories["p1"] = new List<ItemStack> { new ItemStack("item.ore", int.MaxValue - 1) };
            var rCap = PickupRange.ResolveBatch(sCap, new[] { new PickupRequest("r4", "p1", 3, new Vec3(0.0, 0.0, 0.0), 1) }, null, new PickupConfig(3.0, 1, int.MaxValue));
            Check(rCap.Outcomes[0].Status == PickupStatus.InventoryFull && rCap.NextState.Inventories["p1"][0].Count == int.MaxValue - 1 && !rCap.NextState.Items[3].Claimed, "OverflowAndNoPartialWrite");

            var sMp = MakeState(new WorldItem(4, new ItemStack("item.ore", 3), new Vec3(2.0, 0.0, 0.0), false));
            var mpReqs = new[] { new PickupRequest("m1", "p1", 4, new Vec3(0.0, 0.0, 0.0), 5), new PickupRequest("m2", "p2", 4, new Vec3(1.5, 0.0, 0.0), 5), new PickupRequest("m2", "p2", 4, new Vec3(1.5, 0.0, 0.0), 5) };
            var rMp = PickupRange.ResolveBatch(sMp, mpReqs, null, cfg);
            Check(Find(rMp.Outcomes, "m2").Status == PickupStatus.Success && Find(rMp.Outcomes, "m1").Status == PickupStatus.AlreadyClaimed && !rMp.NextState.Inventories.ContainsKey("p1"), "MultiplayerCloserWins");
            Check(rMp.Outcomes.Count == 3 && rMp.Outcomes[1].Status == PickupStatus.DuplicateRequest, "SameBatchDuplicate");

            var sTie = MakeState(new WorldItem(5, new ItemStack("item.ore", 5), new Vec3(1.0, 0.0, 0.0), false));
            sTie.Inventories["p1"] = new List<ItemStack> { new ItemStack("item.wood", 10), new ItemStack("item.stone", 10) };
            var rTie = PickupRange.ResolveBatch(sTie, new[] { new PickupRequest("t1", "p1", 5, new Vec3(0.0, 0.0, 0.0), 5), new PickupRequest("t2", "p2", 5, new Vec3(0.0, 0.0, 0.0), 5) }, null, cfg);
            Check(Find(rTie.Outcomes, "t1").Status == PickupStatus.InventoryFull && Find(rTie.Outcomes, "t2").Status == PickupStatus.Success, "ContenderFallbackOnFull");

            var rBad = PickupRange.ResolveBatch(s0, new[] { new PickupRequest("b1", "p1", 1, new Vec3(double.NaN, 0.0, 0.0), 1), new PickupRequest("b2", "p1", 1, new Vec3(-0.01, 0.0, 0.0), 1) }, null, cfg);
            Check(Find(rBad.Outcomes, "b1").Status == PickupStatus.InvalidInput && Find(rBad.Outcomes, "b2").Status == PickupStatus.OutOfRange, "InvalidAndOutOfRange");
            Check(PickupRange.ResolveBatch(s0, new PickupRequest[0], null, new PickupConfig(0.0, 1, 1)).Outcomes[0].Status == PickupStatus.InvalidInput, "InvalidConfig");

            Console.WriteLine(failures == 0 ? "PASS" : "FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
