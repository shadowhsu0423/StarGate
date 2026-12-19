using System;
using System.Collections.Generic;

namespace StarGate.Proposals.StockTarget
{
    public enum MachineState { IdleFull, Producing, Shortage, Cancelled }

    public struct StockSnapshot
    {
        public int Target, OnHand, InTransit, Reserved, ShortageAmount;
        public MachineState State;
        public string LastNotice;
    }

    public sealed class StockTargetController
    {
        private readonly int _maxStock;
        private readonly int _maxEvents;
        private readonly Dictionary<int, int> _orders = new Dictionary<int, int>();
        private readonly HashSet<int> _seenEvents = new HashSet<int>();
        private readonly Queue<int> _eventOrder = new Queue<int>();
        private int _target, _onHand, _inTransit, _reserved, _shortageAmount, _nextOrderId = 1;
        private MachineState _state = MachineState.IdleFull;
        private string _lastNotice = "stock.idle_full";

        public StockTargetController(int target, int onHand, int maxStock, int maxEvents)
        {
            if (maxStock <= 0 || maxStock > int.MaxValue / 4) throw new ArgumentOutOfRangeException("maxStock");
            if (maxEvents <= 0 || maxEvents > 65536) throw new ArgumentOutOfRangeException("maxEvents");
            if (target < 0 || target > maxStock) throw new ArgumentOutOfRangeException("target");
            if (onHand < 0 || onHand > maxStock) throw new ArgumentOutOfRangeException("onHand");
            _maxStock = maxStock; _maxEvents = maxEvents; _target = target; _onHand = onHand;
            RefreshIdleState();
        }

        public StockSnapshot GetSnapshot()
        {
            StockSnapshot s;
            s.Target = _target; s.OnHand = _onHand; s.InTransit = _inTransit;
            s.Reserved = _reserved; s.ShortageAmount = _shortageAmount;
            s.State = _state; s.LastNotice = _lastNotice;
            return s;
        }

        public bool SetTarget(int eventId, int newTarget)
        {
            if (_seenEvents.Contains(eventId) || newTarget < 0 || newTarget > _maxStock) return false;
            _target = newTarget; _shortageAmount = 0;
            RecordEvent(eventId); RefreshIdleState(); return true;
        }

        public bool Take(int eventId, int amount)
        {
            if (_seenEvents.Contains(eventId) || amount <= 0 || amount > _onHand) return false;
            _onHand -= amount; RecordEvent(eventId); RefreshIdleState(); return true;
        }

        public bool Reserve(int eventId, int amount)
        {
            if (_seenEvents.Contains(eventId) || amount <= 0 || amount > _onHand) return false;
            _onHand -= amount; _reserved += amount; RecordEvent(eventId); RefreshIdleState(); return true;
        }

        public bool ReleaseReserved(int eventId, int amount, bool consume)
        {
            if (_seenEvents.Contains(eventId) || amount <= 0 || amount > _reserved) return false;
            _reserved -= amount;
            if (!consume) _onHand += amount;
            RecordEvent(eventId); RefreshIdleState(); return true;
        }

        public bool PlanOrder(int eventId, int availableMaterials, int maxBatch, out int orderId, out int orderedQty)
        {
            orderId = 0; orderedQty = 0;
            if (_seenEvents.Contains(eventId) || availableMaterials < 0 || maxBatch <= 0 || maxBatch > _maxStock) return false;
            long covered = (long)_onHand + _inTransit;
            if (covered >= _target)
            {
                _shortageAmount = 0; _state = MachineState.IdleFull; _lastNotice = "stock.idle_full";
                RecordEvent(eventId); return true;
            }
            long needed = _target - covered;
            int want = (int)(needed < maxBatch ? needed : maxBatch);
            if ((long)_onHand + _inTransit + _reserved + want > _maxStock) return false;
            int canMake = availableMaterials < want ? availableMaterials : want;
            if (canMake <= 0)
            {
                _shortageAmount = want; _state = MachineState.Shortage; _lastNotice = "stock.shortage_materials";
                RecordEvent(eventId); return true;
            }
            orderId = _nextOrderId++; orderedQty = canMake;
            _orders[orderId] = canMake; _inTransit += canMake;
            _shortageAmount = want - canMake;
            _state = _shortageAmount > 0 ? MachineState.Shortage : MachineState.Producing;
            _lastNotice = _shortageAmount > 0 ? "stock.shortage_partial" : "stock.order_placed";
            RecordEvent(eventId); return true;
        }

        public bool CompleteOrder(int eventId, int orderId)
        {
            int qty;
            if (_seenEvents.Contains(eventId) || !_orders.TryGetValue(orderId, out qty)) return false;
            _orders.Remove(orderId); _inTransit -= qty; _onHand += qty;
            RecordEvent(eventId); RefreshIdleState(); return true;
        }

        public bool CancelOrder(int eventId, int orderId, string reasonKey)
        {
            int qty;
            if (_seenEvents.Contains(eventId) || !_orders.TryGetValue(orderId, out qty)) return false;
            _orders.Remove(orderId); _inTransit -= qty;
            _state = MachineState.Cancelled;
            _lastNotice = string.IsNullOrEmpty(reasonKey) ? "stock.order_cancelled" : reasonKey;
            RecordEvent(eventId); return true;
        }

        private void RefreshIdleState()
        {
            if ((long)_onHand + _inTransit >= _target)
            {
                _shortageAmount = 0; _state = MachineState.IdleFull; _lastNotice = "stock.idle_full";
            }
            else if (_inTransit > 0) { _state = MachineState.Producing; }
        }

        private void RecordEvent(int eventId)
        {
            if (_eventOrder.Count >= _maxEvents) _seenEvents.Remove(_eventOrder.Dequeue());
            _seenEvents.Add(eventId); _eventOrder.Enqueue(eventId);
        }
    }
}
