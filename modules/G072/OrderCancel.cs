using System;

namespace StarGate.Proposals.G072
{
    public enum OrderStatus { Queued = 0, InTransit = 1, Completed = 2, Cancelled = 3 }
    public enum CancelCode { Ok = 0, AlreadyCancelled = 1, AlreadyCompleted = 2, InvalidInput = 3, RefundOverflow = 4 }

    public struct CancelConfig
    {
        public readonly int QueuedRefundBps;
        public readonly int InTransitRefundBps;
        public readonly int MaxBalance;
        public CancelConfig(int queuedRefundBps, int inTransitRefundBps, int maxBalance)
        {
            QueuedRefundBps = queuedRefundBps;
            InTransitRefundBps = inTransitRefundBps;
            MaxBalance = maxBalance;
        }
    }

    public struct OrderState
    {
        public readonly int OrderId;
        public readonly OrderStatus Status;
        public readonly int TotalUnits;
        public readonly int DeliveredUnits;
        public readonly int UnitCost;
        public readonly int RefundedAmount;
        public OrderState(int orderId, OrderStatus status, int totalUnits, int deliveredUnits, int unitCost, int refundedAmount)
        {
            OrderId = orderId;
            Status = status;
            TotalUnits = totalUnits;
            DeliveredUnits = deliveredUnits;
            UnitCost = unitCost;
            RefundedAmount = refundedAmount;
        }
    }

    public struct CancelResult
    {
        public readonly CancelCode Code;
        public readonly OrderState NextOrder;
        public readonly int NextBalance;
        public readonly int RefundDelta;
        public CancelResult(CancelCode code, OrderState nextOrder, int nextBalance, int refundDelta)
        {
            Code = code;
            NextOrder = nextOrder;
            NextBalance = nextBalance;
            RefundDelta = refundDelta;
        }
    }

    public static class OrderCancel
    {
        public const int MaxBps = 10000;

        public static CancelResult Cancel(OrderState order, int currentBalance, CancelConfig config)
        {
            if (!IsValid(order, currentBalance, config))
                return new CancelResult(CancelCode.InvalidInput, order, currentBalance, 0);
            if (order.Status == OrderStatus.Cancelled)
                return new CancelResult(CancelCode.AlreadyCancelled, order, currentBalance, 0);
            if (order.Status == OrderStatus.Completed)
                return new CancelResult(CancelCode.AlreadyCompleted, order, currentBalance, 0);

            int bps = order.Status == OrderStatus.Queued ? config.QueuedRefundBps : config.InTransitRefundBps;
            long remaining = (long)order.TotalUnits - order.DeliveredUnits;
            long gross = remaining * order.UnitCost;
            long refundLong = (gross / MaxBps) * bps + ((gross % MaxBps) * bps) / MaxBps;
            if (refundLong > int.MaxValue || refundLong > (long)config.MaxBalance - currentBalance)
                return new CancelResult(CancelCode.RefundOverflow, order, currentBalance, 0);

            int refund = (int)refundLong;
            OrderState nextOrder = new OrderState(
                order.OrderId, OrderStatus.Cancelled, order.TotalUnits, order.DeliveredUnits, order.UnitCost, refund);
            return new CancelResult(CancelCode.Ok, nextOrder, currentBalance + refund, refund);
        }

        private static bool IsValid(OrderState order, int currentBalance, CancelConfig config)
        {
            if (order.OrderId <= 0 || order.TotalUnits <= 0 || order.UnitCost < 0 || order.RefundedAmount < 0)
                return false;
            if (order.DeliveredUnits < 0 || order.DeliveredUnits > order.TotalUnits)
                return false;
            if (order.Status == OrderStatus.Queued && order.DeliveredUnits != 0)
                return false;
            if (currentBalance < 0 || config.MaxBalance < currentBalance)
                return false;
            if (config.QueuedRefundBps < 0 || config.QueuedRefundBps > MaxBps)
                return false;
            if (config.InTransitRefundBps < 0 || config.InTransitRefundBps > MaxBps)
                return false;
            return Enum.IsDefined(typeof(OrderStatus), order.Status);
        }
    }
}
