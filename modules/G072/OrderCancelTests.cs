using System;

namespace StarGate.Proposals.G072
{
    public static class OrderCancelTests
    {
        private static int failures;

        public static int Main()
        {
            CancelConfig cfg = new CancelConfig(10000, 8000, 1000);
            OrderState queued = new OrderState(1, OrderStatus.Queued, 5, 0, 40, 0);
            CancelResult r1 = OrderCancel.Cancel(queued, 100, cfg);
            Check(r1.Code == CancelCode.Ok && r1.RefundDelta == 200 && r1.NextBalance == 300, "queued");
            Check(r1.NextOrder.Status == OrderStatus.Cancelled && r1.NextOrder.RefundedAmount == 200, "queued state");

            OrderState inTransit = new OrderState(2, OrderStatus.InTransit, 10, 4, 50, 0);
            CancelResult r2 = OrderCancel.Cancel(inTransit, 100, cfg);
            Check(r2.Code == CancelCode.Ok && r2.RefundDelta == 240 && r2.NextBalance == 340, "in-transit");
            Check(r2.NextOrder.Status == OrderStatus.Cancelled && r2.NextOrder.RefundedAmount == 240, "in-transit state");

            CancelResult dup1 = OrderCancel.Cancel(r2.NextOrder, r2.NextBalance, cfg);
            CancelResult dup2 = OrderCancel.Cancel(dup1.NextOrder, dup1.NextBalance, cfg);
            Check(dup1.Code == CancelCode.AlreadyCancelled && dup1.RefundDelta == 0 && dup1.NextBalance == 340, "dup1");
            Check(dup2.Code == CancelCode.AlreadyCancelled && dup2.NextOrder.RefundedAmount == 240, "dup2");

            OrderState done = new OrderState(3, OrderStatus.Completed, 4, 4, 25, 0);
            CancelResult rDone = OrderCancel.Cancel(done, 50, cfg);
            Check(rDone.Code == CancelCode.AlreadyCompleted && rDone.NextOrder.Status == OrderStatus.Completed && rDone.NextBalance == 50, "completed");

            CancelResult over = OrderCancel.Cancel(inTransit, 900, cfg);
            Check(over.Code == CancelCode.RefundOverflow && over.RefundDelta == 0 && over.NextBalance == 900, "cap overflow");
            Check(over.NextOrder.Status == OrderStatus.InTransit && over.NextOrder.RefundedAmount == 0, "no partial write");
            CancelResult rec = OrderCancel.Cancel(over.NextOrder, 700, cfg);
            Check(rec.Code == CancelCode.Ok && rec.RefundDelta == 240 && rec.NextBalance == 940 && rec.NextOrder.Status == OrderStatus.Cancelled, "recovery");

            CancelConfig maxCfg = new CancelConfig(10000, 10000, int.MaxValue);
            CancelResult rHuge = OrderCancel.Cancel(new OrderState(4, OrderStatus.InTransit, 2, 0, int.MaxValue, 0), 0, maxCfg);
            Check(rHuge.Code == CancelCode.RefundOverflow && rHuge.NextOrder.Status == OrderStatus.InTransit, "int32 overflow");
            CancelResult rNear = OrderCancel.Cancel(new OrderState(5, OrderStatus.InTransit, 1, 0, 20, 0), int.MaxValue - 10, maxCfg);
            Check(rNear.Code == CancelCode.RefundOverflow && rNear.NextBalance == int.MaxValue - 10, "balance overflow");

            CancelResult rZero = OrderCancel.Cancel(new OrderState(6, OrderStatus.InTransit, 3, 3, 50, 0), 10, cfg);
            Check(rZero.Code == CancelCode.Ok && rZero.RefundDelta == 0 && rZero.NextOrder.Status == OrderStatus.Cancelled, "zero remaining");
            CancelResult rNoRef = OrderCancel.Cancel(inTransit, 10, new CancelConfig(0, 0, 1000));
            Check(rNoRef.Code == CancelCode.Ok && rNoRef.RefundDelta == 0 && rNoRef.NextBalance == 10, "zero bps");

            CheckInvalid(new OrderState(0, OrderStatus.Queued, 1, 0, 10, 0), 0, cfg, "id<=0");
            CheckInvalid(new OrderState(7, OrderStatus.Queued, 0, 0, 10, 0), 0, cfg, "units<=0");
            CheckInvalid(new OrderState(7, OrderStatus.Queued, 2, 1, 10, 0), 0, cfg, "queued delivered");
            CheckInvalid(new OrderState(7, OrderStatus.InTransit, 2, 3, 10, 0), 0, cfg, "delivered>total");
            CheckInvalid(new OrderState(7, OrderStatus.InTransit, 2, 0, -1, 0), 0, cfg, "neg cost");
            CheckInvalid(new OrderState(7, (OrderStatus)99, 2, 0, 10, 0), 0, cfg, "bad status");
            CheckInvalid(inTransit, -1, cfg, "neg balance");
            CheckInvalid(inTransit, 10, new CancelConfig(10001, 8000, 1000), "bad bps");

            Console.WriteLine(failures == 0 ? "PASS" : "FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void CheckInvalid(OrderState order, int balance, CancelConfig cfg, string name)
        {
            CancelResult res = OrderCancel.Cancel(order, balance, cfg);
            Check(res.Code == CancelCode.InvalidInput && res.RefundDelta == 0 && res.NextBalance == balance && res.NextOrder.Status == order.Status, name);
        }

        private static void Check(bool cond, string name)
        {
            if (!cond)
            {
                failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }
    }
}
