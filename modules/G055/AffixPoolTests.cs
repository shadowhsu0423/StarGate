using System;

namespace StarGate.Proposals.G055
{
    public static class AffixPoolTests
    {
        private static int _failed;

        private static void Check(bool cond, string name)
        {
            if (cond) return;
            _failed++;
            Console.Error.WriteLine("FAIL: " + name);
        }

        public static int Main()
        {
            AffixRule[] cat = new AffixRule[]
            {
                new AffixRule("affix.fire", "group.elem", new string[] { "mat.steel" }, new string[] { "src.forge" }, 10),
                new AffixRule("affix.ice", "group.elem", new string[] { "mat.steel" }, new string[] { "src.forge" }, 12),
                new AffixRule("affix.light", "", new string[] { "mat.steel", "mat.wood" }, null, 5),
                new AffixRule("affix.heavy", "", null, new string[] { "src.loot" }, int.MaxValue)
            };

            AffixEvalResult r1 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.forge", 2, null, new string[] { "affix.fire", "affix.light" });
            Check(r1.Ok && r1.AppliedIds.Length == 2 && r1.TotalWeight == 15, "normal_batch");
            AffixRule[] compat = AffixPool.FilterCompatible(cat, "mat.steel", "src.forge", 2, new string[] { "affix.fire" });
            Check(compat.Length == 1 && compat[0].Id == "affix.light", "filter_compatible");
            AffixEvalResult r2 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.forge", 3, new string[] { "affix.fire" }, new string[] { "affix.light", "affix.ice" });
            Check(!r2.Ok && r2.Error == AffixError.ConflictGroup && r2.AppliedIds.Length == 1 && r2.TotalWeight == 10, "conflict_atomic");
            AffixEvalResult r3 = AffixPool.TryApplyBatch(cat, "mat.wood", "src.forge", 2, null, new string[] { "affix.fire" });
            Check(!r3.Ok && r3.Error == AffixError.MaterialMismatch, "material_mismatch");
            AffixEvalResult r4 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.loot", 2, null, new string[] { "affix.fire" });
            Check(!r4.Ok && r4.Error == AffixError.SourceMismatch, "source_mismatch");
            AffixEvalResult r5 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.forge", 2, null, new string[] { "affix.light", "affix.light" });
            Check(!r5.Ok && r5.Error == AffixError.DuplicateAffix && r5.AppliedIds.Length == 0, "duplicate_input");
            AffixEvalResult r6 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.forge", 0, null, new string[] { "affix.light" });
            Check(!r6.Ok && r6.Error == AffixError.CapacityExceeded, "capacity_zero");
            AffixEvalResult r7 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.loot", 2, new string[] { "affix.heavy" }, new string[] { "affix.light" });
            Check(!r7.Ok && r7.Error == AffixError.WeightOverflow && r7.AppliedIds.Length == 1, "weight_overflow");
            AffixEvalResult r8 = AffixPool.TryApplyBatch(cat, "mat.steel", "src.forge", 2, r2.AppliedIds, new string[] { "affix.light" });
            Check(r8.Ok && r8.AppliedIds.Length == 2 && r8.TotalWeight == 15, "error_recovery");
            AffixEvalResult r9 = AffixPool.TryApplyBatch(null, "mat.steel", "src.forge", -1, null, null);
            Check(!r9.Ok && r9.Error == AffixError.InvalidInput, "invalid_input");
            Console.WriteLine(_failed == 0 ? "PASS: G055 AffixPoolTests" : "FAILURES: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
