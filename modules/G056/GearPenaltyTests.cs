using System;

namespace StarGate.Proposals.G056
{
    public static class GearPenaltyTests
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            if (!condition) { _failures++; Console.WriteLine("FAIL: " + name); }
        }

        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

        public static int Main()
        {
            GearPenaltyConfig cfg = new GearPenaltyConfig(0.75, 0.20, 1.0);
            GearEquipState state = new GearEquipState();
            GearEvalResult r;

            // 1. Normal: meets requirement
            Check(state.TryEquip("item.sword_iron", new int[] { 10, 10 }, new int[] { 10, 8 }, 100, cfg, out r), "ok_ret");
            Check(r.AllowEquip && !r.IsUnderStat && Near(r.EffectCap, 1.0) && r.EffectivePower == 100 && r.HintKey == "hint.gear.ok", "ok_val");

            // 2. Normal: under-stat capped and floor
            Check(state.TryEquip("item.lance_steel", new int[] { 9, 10 }, new int[] { 10, 10 }, 100, cfg, out r), "cap_ret");
            Check(r.AllowEquip && r.IsUnderStat && Near(r.EffectCap, 0.75) && r.EffectivePower == 75 && r.MaxDeficit == 1 && r.HintKey == "hint.gear.under_stat_capped", "cap_val");
            Check(GearPenaltyEvaluator.TryEvaluate(new int[] { 1, 10 }, new int[] { 10, 10 }, 100, cfg, out r), "floor_ret");
            Check(r.AllowEquip && Near(r.EffectCap, 0.20) && r.EffectivePower == 20 && r.MaxDeficit == 9 && r.HintKey == "hint.gear.under_stat_floor", "floor_val");

            // 3. Boundary & no overflow
            Check(GearPenaltyEvaluator.TryEvaluate(new int[] { 0 }, new int[] { 0 }, 0, cfg, out r), "zero_ret");
            Check(r.AllowEquip && !r.IsUnderStat && r.EffectivePower == 0, "zero_val");
            Check(GearPenaltyEvaluator.TryEvaluate(new int[] { 0 }, new int[] { int.MaxValue }, int.MaxValue, cfg, out r), "max_ret");
            Check(r.AllowEquip && r.MaxDeficit == int.MaxValue && r.EffectivePower == 429496729 && r.HintKey == "hint.gear.under_stat_floor", "max_val");

            // 4. Error handling, no partial write, and recovery
            Check(!state.TryEquip("item.bad", new int[] { -1 }, new int[] { 5 }, 50, cfg, out r) && r.Error == GearEvalError.InvalidStats, "neg_stat");
            Check(!state.TryEquip("item.bad", new int[] { 5 }, new int[] { 5, 5 }, 50, cfg, out r) && r.Error == GearEvalError.InvalidStats, "len_mismatch");
            Check(!state.TryEquip("item.bad", new int[] { 5 }, new int[] { 5 }, -1, cfg, out r) && r.Error == GearEvalError.InvalidBasePower, "neg_pow");
            Check(!state.TryEquip("item.bad", new int[] { 5 }, new int[] { 5 }, 50, new GearPenaltyConfig(double.NaN, 0.2, 1.0), out r) && r.Error == GearEvalError.InvalidConfig, "nan_cfg");
            Check(!state.TryEquip(" ", new int[] { 5 }, new int[] { 5 }, 50, cfg, out r) && r.Error == GearEvalError.InvalidItemKey, "empty_key");
            Check(state.EquippedItemKey == "item.lance_steel" && state.CurrentResult.EffectivePower == 75, "no_partial_write");
            Check(state.TryEquip("item.axe_copper", new int[] { 12 }, new int[] { 10 }, 80, cfg, out r) && state.EquippedItemKey == "item.axe_copper" && r.EffectivePower == 80, "recover");

            // 5. Repeated input idempotency
            GearEvalResult r2;
            Check(state.TryEquip("item.axe_copper", new int[] { 12 }, new int[] { 10 }, 80, cfg, out r2), "repeat_ret");
            Check(r.AllowEquip == r2.AllowEquip && Near(r.EffectCap, r2.EffectCap) && r.EffectivePower == r2.EffectivePower && r.HintKey == r2.HintKey, "repeat_eq");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
