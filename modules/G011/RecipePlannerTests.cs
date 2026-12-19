using System;
using System.Collections.Generic;
using StarGate.Proposals.RecipePlanner;

public static class RecipePlannerTests
{
    private static int _fails;
    private static void Assert(bool cond, string name)
    {
        if (!cond) { _fails++; Console.WriteLine("FAIL: " + name); }
    }

    public static int Main()
    {
        Dictionary<string, Recipe> recipes = new Dictionary<string, Recipe>(StringComparer.Ordinal);
        recipes["item.plate"] = new Recipe("item.plate", 3, new Dictionary<string, int> { { "item.ore", 2 } });
        recipes["item.gear"] = new Recipe("item.gear", 1, new Dictionary<string, int> { { "item.plate", 2 } });
        recipes["item.frame"] = new Recipe("item.frame", 1, new Dictionary<string, int> { { "item.plate", 2 }, { "item.gear", 1 } });
        recipes["item.relic"] = new Recipe("item.relic", 1, new Dictionary<string, int> { { "item.rare", 2 } });
        recipes["item.cyc_a"] = new Recipe("item.cyc_a", 1, new Dictionary<string, int> { { "item.cyc_b", 1 } });
        recipes["item.cyc_b"] = new Recipe("item.cyc_b", 1, new Dictionary<string, int> { { "item.cyc_a", 1 } });
        recipes["item.huge"] = new Recipe("item.huge", 1, new Dictionary<string, int> { { "item.ore", 100000 } });

        // 1. 共享中間件 + 優先消耗已備中間件 + 產量取整與剩餘重用
        Dictionary<string, int> inv1 = new Dictionary<string, int> { { "item.plate", 1 }, { "item.ore", 5 } };
        PlanResult r1 = RecipePlanner.Plan("item.frame", 1, recipes, inv1, null, null);
        Assert(r1.Status == PlanStatus.Ok, "shared_ok");
        Assert(r1.Consumed["item.plate"] == 1 && r1.Consumed["item.ore"] == 2, "shared_consumed");
        Assert(r1.CraftBatches["item.plate"] == 1 && r1.CraftBatches["item.gear"] == 1, "shared_batches");
        Assert(r1.Surplus.Count == 0 && inv1["item.plate"] == 1, "shared_surplus_and_immutable");

        // 2. 鎖定稀有材料：不消耗庫存且列入缺料，無部分提交
        Dictionary<string, int> inv2 = new Dictionary<string, int> { { "item.rare", 5 } };
        HashSet<string> locked = new HashSet<string> { "item.rare" };
        PlanResult r2 = RecipePlanner.Plan("item.relic", 1, recipes, inv2, locked, null);
        Assert(r2.Status == PlanStatus.MissingMaterials && r2.Missing["item.rare"] == 2, "locked_missing");
        Assert(r2.Consumed.Count == 0 && r2.CraftBatches.Count == 0 && inv2["item.rare"] == 5, "locked_no_commit");

        // 3. 庫存不足：完整缺料且不改動原庫存
        Dictionary<string, int> inv3 = new Dictionary<string, int> { { "item.ore", 1 } };
        PlanResult r3 = RecipePlanner.Plan("item.plate", 1, recipes, inv3, null, null);
        Assert(r3.Status == PlanStatus.MissingMaterials && r3.Missing["item.ore"] == 1, "shortage_missing");
        Assert(r3.Consumed.Count == 0 && inv3["item.ore"] == 1, "shortage_no_commit");

        // 4. 循環配方偵測
        PlanResult r4 = RecipePlanner.Plan("item.cyc_a", 1, recipes, inv3, null, null);
        Assert(r4.Status == PlanStatus.CycleDetected && r4.Consumed.Count == 0, "cycle_detected");

        // 5. 溢位保護
        PlanResult r5 = RecipePlanner.Plan("item.huge", 30000, recipes, inv3, null, new PlanLimits(8, 64, 50000));
        Assert(r5.Status == PlanStatus.Overflow && r5.Consumed.Count == 0, "overflow_guard");

        // 6. 上限與無效輸入保護
        PlanResult r6 = RecipePlanner.Plan("item.frame", 1, recipes, inv1, null, new PlanLimits(1, 64, 100));
        Assert(r6.Status == PlanStatus.LimitExceeded, "depth_limit");
        PlanResult r7 = RecipePlanner.Plan("item.frame", 0, recipes, inv1, null, null);
        Assert(r7.Status == PlanStatus.InvalidInput, "invalid_count");

        Console.WriteLine(_fails == 0 ? "PASS" : "FAIL: " + _fails);
        return _fails == 0 ? 0 : 1;
    }
}
