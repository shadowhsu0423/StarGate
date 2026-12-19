using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G071
{
    public enum ReserveError { None, InvalidInput, Overflow, DuplicateId, InsufficientStock, NotFound, Expired, CapacityExceeded }

    public sealed class DepotConfig
    {
        public readonly long DefaultTtlTicks; public readonly int MaxActiveReservations;
        public DepotConfig(long defaultTtlTicks, int maxActiveReservations) { DefaultTtlTicks = defaultTtlTicks; MaxActiveReservations = maxActiveReservations; }
    }

    public sealed class Reservation
    {
        public readonly string Id, LineId; public readonly long ExpiresAtTick;
        internal readonly Dictionary<string, int> Items;
        internal Reservation(string id, string lineId, long expiresAtTick, Dictionary<string, int> items)
        { Id = id; LineId = lineId; ExpiresAtTick = expiresAtTick; Items = new Dictionary<string, int>(items, StringComparer.Ordinal); }
        public int GetQuantity(string itemKey) { int q; return itemKey != null && Items.TryGetValue(itemKey, out q) ? q : 0; }
    }

    public sealed class DepotState
    {
        internal readonly Dictionary<string, int> Stock;
        internal readonly Dictionary<string, Reservation> Active;
        public DepotState() : this(new Dictionary<string, int>(StringComparer.Ordinal), new Dictionary<string, Reservation>(StringComparer.Ordinal)) { }
        internal DepotState(Dictionary<string, int> stock, Dictionary<string, Reservation> active) { Stock = stock; Active = active; }
        public int ActiveCount { get { return Active.Count; } }
        public int GetAvailable(string itemKey) { int q; return itemKey != null && Stock.TryGetValue(itemKey, out q) ? q : 0; }
        public bool TryGetReservation(string id, out Reservation res) { if (string.IsNullOrEmpty(id)) { res = null; return false; } return Active.TryGetValue(id, out res); }
    }

    public sealed class DepotResult
    {
        public readonly bool Ok; public readonly ReserveError Error; public readonly DepotState State; public readonly int ReleasedCount;
        public DepotResult(bool ok, ReserveError error, DepotState state, int releasedCount) { Ok = ok; Error = error; State = state; ReleasedCount = releasedCount; }
    }

    public static class DepotReserve
    {
        private static DepotResult Fail(DepotState s, ReserveError e) { return new DepotResult(false, e, s, 0); }

        public static DepotResult AddStock(DepotState state, string itemKey, int amount)
        {
            if (state == null || string.IsNullOrEmpty(itemKey) || amount <= 0) return Fail(state, ReserveError.InvalidInput);
            int cur = state.GetAvailable(itemKey); if (int.MaxValue - cur < amount) return Fail(state, ReserveError.Overflow);
            var next = new Dictionary<string, int>(state.Stock, StringComparer.Ordinal);
            next[itemKey] = cur + amount;
            return new DepotResult(true, ReserveError.None, new DepotState(next, state.Active), 0);
        }

        public static DepotResult Expire(DepotState state, long nowTick)
        {
            if (state == null || nowTick < 0) return Fail(state, ReserveError.InvalidInput);
            var expired = new List<Reservation>();
            foreach (var r in state.Active.Values) if (nowTick >= r.ExpiresAtTick) expired.Add(r);
            if (expired.Count == 0) return new DepotResult(true, ReserveError.None, state, 0);
            var nextStock = new Dictionary<string, int>(state.Stock, StringComparer.Ordinal);
            var nextActive = new Dictionary<string, Reservation>(state.Active, StringComparer.Ordinal);
            foreach (var r in expired) { if (!TryReturn(nextStock, r.Items)) return Fail(state, ReserveError.Overflow); nextActive.Remove(r.Id); }
            return new DepotResult(true, ReserveError.None, new DepotState(nextStock, nextActive), expired.Count);
        }

        public static DepotResult TryReserve(DepotState state, DepotConfig cfg, string id, string lineId, IDictionary<string, int> items, long nowTick, long ttlTicks)
        {
            if (state == null || cfg == null || cfg.DefaultTtlTicks <= 0 || cfg.MaxActiveReservations <= 0 ||
                string.IsNullOrEmpty(id) || string.IsNullOrEmpty(lineId) || items == null || items.Count == 0 || nowTick < 0 || ttlTicks < 0)
                return Fail(state, ReserveError.InvalidInput);
            long ttl = ttlTicks > 0 ? ttlTicks : cfg.DefaultTtlTicks;
            if (nowTick > long.MaxValue - ttl) return Fail(state, ReserveError.Overflow);
            DepotResult exp = Expire(state, nowTick); if (!exp.Ok) return Fail(state, exp.Error);
            DepotState work = exp.State;
            if (work.Active.ContainsKey(id)) return Fail(state, ReserveError.DuplicateId);
            if (work.Active.Count >= cfg.MaxActiveReservations) return Fail(state, ReserveError.CapacityExceeded);
            var nextStock = new Dictionary<string, int>(work.Stock, StringComparer.Ordinal);
            var copy = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var kv in items)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0) return Fail(state, ReserveError.InvalidInput);
                int avail = work.GetAvailable(kv.Key); if (avail < kv.Value) return Fail(state, ReserveError.InsufficientStock);
                nextStock[kv.Key] = avail - kv.Value; copy[kv.Key] = kv.Value;
            }
            var nextActive = new Dictionary<string, Reservation>(work.Active, StringComparer.Ordinal);
            nextActive[id] = new Reservation(id, lineId, nowTick + ttl, copy);
            return new DepotResult(true, ReserveError.None, new DepotState(nextStock, nextActive), exp.ReleasedCount);
        }

        public static DepotResult Commit(DepotState state, string id, long nowTick)
        {
            if (state == null || string.IsNullOrEmpty(id) || nowTick < 0) return Fail(state, ReserveError.InvalidInput);
            Reservation res; if (!state.Active.TryGetValue(id, out res)) return Fail(state, ReserveError.NotFound);
            if (nowTick >= res.ExpiresAtTick) return Fail(state, ReserveError.Expired);
            var nextActive = new Dictionary<string, Reservation>(state.Active, StringComparer.Ordinal);
            nextActive.Remove(id);
            return new DepotResult(true, ReserveError.None, new DepotState(state.Stock, nextActive), 0);
        }

        public static DepotResult Release(DepotState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return Fail(state, ReserveError.InvalidInput);
            Reservation res; if (!state.Active.TryGetValue(id, out res)) return Fail(state, ReserveError.NotFound);
            var nextStock = new Dictionary<string, int>(state.Stock, StringComparer.Ordinal);
            if (!TryReturn(nextStock, res.Items)) return Fail(state, ReserveError.Overflow);
            var nextActive = new Dictionary<string, Reservation>(state.Active, StringComparer.Ordinal);
            nextActive.Remove(id);
            return new DepotResult(true, ReserveError.None, new DepotState(nextStock, nextActive), 1);
        }

        private static bool TryReturn(Dictionary<string, int> stock, Dictionary<string, int> items)
        {
            foreach (var kv in items) { int cur; stock.TryGetValue(kv.Key, out cur); if (int.MaxValue - cur < kv.Value) return false; stock[kv.Key] = cur + kv.Value; }
            return true;
        }
    }
}
