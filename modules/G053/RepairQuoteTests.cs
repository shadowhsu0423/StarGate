using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G053
{
    public static class RepairQuoteTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); } }
        public static int Main()
        {
            var cfg = new RepairConfig(1, new List<MaterialCost> { new MaterialCost("item.ore", 2), new MaterialCost("item.alloy", 1) });
            var mats = new Dictionary<string, int> { { "item.ore", 100 }, { "item.alloy", 50 } };
            var s0 = new RepairState(100, mats, null, null);
            var tool = new ItemSnapshot("item.pickaxe", 40, 100);
            RepairResult r1 = RepairQuoteEngine.CreatePreview(s0, "req.1", tool, cfg, 30);
            Check(r1.Ok && r1.Quote.BeforeDurability == 40 && r1.Quote.AfterDurability == 70 && r1.Quote.DurabilityDelta == 30, "preview_delta");
            Check(r1.Quote.Status == RepairQuoteStatus.Pending && r1.State.AvailableMaterials["item.ore"] == 40 && r1.State.AvailableMaterials["item.alloy"] == 20 && r1.State.AvailableEnergy == 70, "preview_reserve");
            Check(s0.AvailableMaterials["item.ore"] == 100 && s0.AvailableEnergy == 100, "immutable_origin");
            Check(RepairQuoteEngine.CreatePreview(r1.State, "req.1", tool, cfg, 10).Error == RepairError.DuplicateRequest, "dup_pending");
            RepairResult r2 = RepairQuoteEngine.Confirm(r1.State, "req.1");
            Check(r2.Ok && r2.Quote.Status == RepairQuoteStatus.Confirmed && r2.State.PendingQuote == null && r2.State.AvailableMaterials["item.ore"] == 40, "confirm_ok");
            Check(RepairQuoteEngine.Confirm(r2.State, "req.1").Error == RepairError.DuplicateRequest, "dup_confirm");
            Check(RepairQuoteEngine.CreatePreview(r2.State, "req.1", tool, cfg, 5).Error == RepairError.DuplicateRequest, "dup_after_confirm");
            RepairResult r3 = RepairQuoteEngine.CreatePreview(s0, "req.2", new ItemSnapshot("item.pickaxe", 80, 100), cfg, 999);
            Check(r3.Ok && r3.Quote.AfterDurability == 100 && r3.Quote.DurabilityDelta == 20 && r3.State.AvailableMaterials["item.ore"] == 60, "clamp_max");
            RepairResult r4 = RepairQuoteEngine.Cancel(r3.State, "req.2");
            Check(r4.Ok && r4.Quote.Status == RepairQuoteStatus.Cancelled && r4.State.PendingQuote == null && r4.State.AvailableMaterials["item.ore"] == 100 && r4.State.AvailableEnergy == 100, "cancel_restore");
            Check(RepairQuoteEngine.Cancel(r4.State, "req.2").Error == RepairError.InvalidState, "cancel_again");
            Check(RepairQuoteEngine.CreatePreview(r4.State, "req.2", tool, cfg, 10).Ok, "recover_after_cancel");
            Check(RepairQuoteEngine.CreatePreview(s0, "req.3", new ItemSnapshot("item.pickaxe", 0, 100), cfg, 10).Error == RepairError.ItemDestroyed, "zero_destroyed");
            Check(RepairQuoteEngine.CreatePreview(s0, "req.4", new ItemSnapshot("item.pickaxe", 100, 100), cfg, 10).Error == RepairError.AlreadyFull, "already_full");
            var lowAlloy = new RepairState(100, new Dictionary<string, int> { { "item.ore", 100 }, { "item.alloy", 5 } }, null, null);
            RepairResult r5 = RepairQuoteEngine.CreatePreview(lowAlloy, "req.5", tool, cfg, 10);
            Check(!r5.Ok && r5.Error == RepairError.InsufficientMaterial && r5.State.AvailableMaterials["item.ore"] == 100 && r5.State.AvailableEnergy == 100 && r5.State.PendingQuote == null, "no_partial_mat");
            RepairResult r6 = RepairQuoteEngine.CreatePreview(new RepairState(5, mats, null, null), "req.6", tool, cfg, 10);
            Check(!r6.Ok && r6.Error == RepairError.InsufficientEnergy && r6.State.AvailableMaterials["item.ore"] == 100, "no_partial_energy");
            var bigCfg = new RepairConfig(1, new List<MaterialCost> { new MaterialCost("item.ore", int.MaxValue) });
            RepairResult r7 = RepairQuoteEngine.CreatePreview(s0, "req.7", tool, bigCfg, 2);
            Check(!r7.Ok && r7.Error == RepairError.ArithmeticOverflow && r7.State.AvailableMaterials["item.ore"] == 100, "overflow_guard");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED=" + _failed); return _failed == 0 ? 0 : 1;
        }
    }
}
