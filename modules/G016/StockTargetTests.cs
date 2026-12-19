using System;

namespace StarGate.Proposals.StockTarget
{
    public static class StockTargetTests
    {
        private static int _failures;

        private static void Check(bool cond, string name)
        {
            if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            int oid, qty;
            // 1. Take 1, restock 1, no duplicate order, idle when full
            StockTargetController c = new StockTargetController(5, 5, 10, 64);
            Check(c.GetSnapshot().State == MachineState.IdleFull, "init_idle");
            Check(c.Take(1, 1), "take_one");
            Check(c.PlanOrder(2, 10, 5, out oid, out qty) && qty == 1, "restock_one");
            int oid2, qty2;
            Check(c.PlanOrder(3, 10, 5, out oid2, out qty2) && qty2 == 0, "no_dup_order");
            Check(c.CompleteOrder(4, oid) && c.GetSnapshot().OnHand == 5 && c.GetSnapshot().State == MachineState.IdleFull, "complete_idle");

            // 2. Duplicate event idempotency
            Check(!c.Take(1, 1) && c.GetSnapshot().OnHand == 5, "dup_event_noop");

            // 3. Cancel in-transit & shortage explicit
            Check(c.Reserve(5, 2) && c.GetSnapshot().OnHand == 3 && c.GetSnapshot().Reserved == 2, "reserve_mutex");
            Check(c.PlanOrder(6, 10, 5, out oid, out qty) && qty == 2, "order_after_reserve");
            Check(c.CancelOrder(7, oid, "stock.cancel_player"), "cancel_order");
            StockSnapshot s = c.GetSnapshot();
            Check(s.InTransit == 0 && s.State == MachineState.Cancelled && s.LastNotice == "stock.cancel_player", "cancel_state");
            Check(c.PlanOrder(8, 0, 5, out oid2, out qty2) && qty2 == 0, "shortage_plan");
            s = c.GetSnapshot();
            Check(s.State == MachineState.Shortage && s.ShortageAmount == 2 && s.LastNotice == "stock.shortage_materials", "shortage_explicit");

            // 4. Lower target -> idle full, no new order
            Check(c.SetTarget(9, 2), "lower_target");
            Check(c.PlanOrder(10, 10, 5, out oid2, out qty2) && qty2 == 0 && c.GetSnapshot().State == MachineState.IdleFull, "lower_target_idle");

            // 5. Overflow guard & atomic failure (no partial commit)
            StockTargetController o = new StockTargetController(10, 2, 10, 64);
            Check(o.Reserve(1, 2), "ovf_reserve");
            StockSnapshot before = o.GetSnapshot();
            Check(!o.PlanOrder(2, 100, 10, out oid, out qty), "ovf_reject");
            StockSnapshot after = o.GetSnapshot();
            Check(before.OnHand == after.OnHand && before.InTransit == after.InTransit && before.Reserved == after.Reserved, "ovf_atomic");
            Check(o.ReleaseReserved(3, 2, true) && o.GetSnapshot().Reserved == 0, "release_consume");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
