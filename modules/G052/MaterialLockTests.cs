using System;

namespace StarGate.Proposals.G052
{
    public static class MaterialLockTests
    {
        private static int failures;

        private static void Check(bool condition, string name)
        {
            if (!condition) { failures++; Console.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            bool threw = false;
            try { new MaterialLockConfig(3, 1, true); } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "InvalidThresholdThrows");
            MaterialLockState s = new MaterialLockState(new MaterialLockConfig(3, 2, true));
            Check(s.AddStock("item.iron", 20) && s.AddStock("item.star_ore", 10), "AddStockNormal");
            Check(!s.AddStock("item.iron", 0) && !s.AddStock(" ", 5) && !s.AddStock("item.iron", int.MaxValue), "AddStockBoundaryOverflow");
            Check(s.GetStock("item.iron") == 20, "StockUnchangedAfterOverflow");
            CraftIngredient[] normal = new CraftIngredient[] { new CraftIngredient("item.iron", 1, 2), new CraftIngredient("item.iron", 1, 1) };
            CraftCheckResult r1 = s.TryConsumeForCraft(normal, 3, false);
            Check(r1.Status == CraftCheckStatus.Allowed && r1.Consumed["item.iron"] == 9 && s.GetStock("item.iron") == 11, "DuplicateIngredientBatchNormal");

            CraftIngredient[] mixed = new CraftIngredient[] { new CraftIngredient("item.iron", 1, 2), new CraftIngredient("item.star_ore", 3, 1) };
            CraftCheckResult r2 = s.TryConsumeForCraft(mixed, 2, true);
            Check(r2.Status == CraftCheckStatus.BlockedByBatchProtection && r2.BlockedItemKey == "item.star_ore" && r2.Reason == LockReason.AutoRarity, "BatchBlocksRareEvenConfirmed");
            Check(s.GetStock("item.iron") == 11 && s.GetStock("item.star_ore") == 10, "NoPartialWriteOnBatchBlock");

            CraftCheckResult r3 = s.TryConsumeForCraft(mixed, 1, false);
            Check(r3.Status == CraftCheckStatus.BlockedByMaterialLock && s.GetStock("item.iron") == 11, "SingleRareNeedsConfirm");
            CraftCheckResult r4 = s.TryConsumeForCraft(mixed, 1, true);
            Check(r4.Status == CraftCheckStatus.Allowed && s.GetStock("item.iron") == 9 && s.GetStock("item.star_ore") == 9, "SingleRareConfirmedAllowed");

            Check(s.SetManualLock("item.iron", true) && s.SetManualLock("item.iron", true), "DuplicateManualLockIdempotent");
            CraftCheckResult r5 = s.TryConsumeForCraft(new CraftIngredient[] { new CraftIngredient("item.iron", 1, 1) }, 1, true);
            Check(r5.Status == CraftCheckStatus.BlockedByMaterialLock && r5.Reason == LockReason.ManualLock, "ManualLockBlocksSingle");
            Check(s.SetManualLock("item.iron", false) && s.SetManualLock("item.star_ore", false), "UnlockRecovery");
            CraftCheckResult r6 = s.TryConsumeForCraft(mixed, 2, false);
            Check(r6.Status == CraftCheckStatus.Allowed && s.GetStock("item.iron") == 5 && s.GetStock("item.star_ore") == 7, "RecoveredBatchCraftSucceeds");

            CraftCheckResult r7 = s.TryConsumeForCraft(new CraftIngredient[] { new CraftIngredient("item.iron", 1, 1), new CraftIngredient("item.star_ore", 3, 100) }, 1, false);
            Check(r7.Status == CraftCheckStatus.InsufficientStock && s.GetStock("item.iron") == 5, "NoPartialWriteOnInsufficient");
            CraftCheckResult r8 = s.TryConsumeForCraft(new CraftIngredient[] { new CraftIngredient("item.iron", 1, int.MaxValue) }, 2, false);
            Check(r8.Status == CraftCheckStatus.Overflow && s.GetStock("item.iron") == 5, "CraftOverflowRejected");
            CraftCheckResult r9 = s.TryConsumeForCraft(new CraftIngredient[0], 1, false);
            Check(r9.Status == CraftCheckStatus.InvalidInput && s.TryConsumeForCraft(mixed, 0, false).Status == CraftCheckStatus.InvalidInput, "InvalidInputsRejected");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
