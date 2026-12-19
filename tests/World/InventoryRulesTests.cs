using System;

namespace StarGate.World
{
    public static class InventoryRulesTests
    {
        private static int failures;
        private static void Check(bool cond, string name)
        {
            if (!cond) { failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            ItemDef ore = new ItemDef("item.ore", 10, 50, false);
            ItemDef sword = new ItemDef("equip.sword", 1, 1200, true);
            Inventory inv = new Inventory(2, 2000);

            Check(inv.TryAdd(ore, 6, null) == InventoryError.None, "add_ore_6");
            Check(inv.TryAdd(sword, 1, "eq-1") == InventoryError.None, "add_sword_1");
            Check(inv.UsedSlots == 2 && inv.CurrentWeightGrams == 1500, "full_slots_state");
            Check(inv.TryAdd(ore, 4, null) == InventoryError.None && inv.UsedSlots == 2 && inv.CurrentWeightGrams == 1700, "topup_when_full");
            Check(inv.TryAdd(ore, 1, null) == InventoryError.FullSlots && inv.CurrentWeightGrams == 1700, "reject_full_no_mutate");
            Check(inv.TryAdd(sword, 1, "eq-1") == InventoryError.DuplicateInstance && inv.UsedSlots == 2, "reject_dup_instance");
            Check(inv.TryAdd(new ItemDef("item.ore", 10, 500, false), 1, null) == InventoryError.Overweight && inv.CurrentWeightGrams == 1700, "reject_overweight");
            Check(inv.TryRemove("item.ore", 11, null) == InventoryError.InsufficientCount && inv.CurrentWeightGrams == 1700, "reject_remove_atomic");
            Check(inv.TryRemove("item.ore", 4, null) == InventoryError.None && inv.CurrentWeightGrams == 1500, "remove_ore_4");
            Check(inv.TryRemove("equip.sword", 1, "eq-1") == InventoryError.None && inv.UsedSlots == 1 && inv.CurrentWeightGrams == 300, "remove_sword");
            Check(inv.TryAdd(sword, 1, "eq-1") == InventoryError.None, "readd_removed_instance");

            Inventory big = new Inventory(5, long.MaxValue);
            ItemDef heavy = new ItemDef("item.heavy", int.MaxValue, int.MaxValue, false);
            Check(big.TryAdd(heavy, int.MaxValue, null) == InventoryError.None, "heavy_1");
            Check(big.TryAdd(heavy, int.MaxValue, null) == InventoryError.None, "heavy_2");
            long before = big.CurrentWeightGrams;
            Check(big.TryAdd(heavy, int.MaxValue, null) == InventoryError.Overflow && big.CurrentWeightGrams == before && big.UsedSlots == 2, "reject_overflow_atomic");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES=" + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
