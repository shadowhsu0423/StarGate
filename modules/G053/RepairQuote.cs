using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G053
{
    public enum RepairQuoteStatus { None, Pending, Confirmed, Cancelled }
    public enum RepairError { None, InvalidInput, ItemDestroyed, AlreadyFull, InsufficientMaterial, InsufficientEnergy, DuplicateRequest, InvalidState, ArithmeticOverflow }
    public sealed class MaterialCost
    {
        public readonly string ItemKey; public readonly int PerPoint;
        public MaterialCost(string itemKey, int perPoint) { ItemKey = itemKey; PerPoint = perPoint; }
    }
    public sealed class RepairConfig
    {
        public readonly int EnergyPerPoint; public readonly IList<MaterialCost> Costs;
        public RepairConfig(int energyPerPoint, IList<MaterialCost> costs) { EnergyPerPoint = energyPerPoint; Costs = costs ?? new List<MaterialCost>(); }
    }
    public sealed class ItemSnapshot
    {
        public readonly string ItemKey; public readonly int CurrentDurability, MaxDurability;
        public ItemSnapshot(string itemKey, int currentDurability, int maxDurability) { ItemKey = itemKey; CurrentDurability = currentDurability; MaxDurability = maxDurability; }
    }
    public sealed class RepairQuote
    {
        public readonly string RequestId, ItemKey;
        public readonly int BeforeDurability, AfterDurability, DurabilityDelta, ReservedEnergy;
        public readonly IDictionary<string, int> ReservedMaterials;
        public readonly RepairQuoteStatus Status;
        public RepairQuote(string requestId, string itemKey, int beforeDurability, int afterDurability,
            int reservedEnergy, IDictionary<string, int> reservedMaterials, RepairQuoteStatus status)
        {
            RequestId = requestId; ItemKey = itemKey; BeforeDurability = beforeDurability;
            AfterDurability = afterDurability; DurabilityDelta = afterDurability - beforeDurability;
            ReservedEnergy = reservedEnergy; ReservedMaterials = reservedMaterials; Status = status;
        }
    }
    public sealed class RepairState
    {
        public readonly int AvailableEnergy;
        public readonly IDictionary<string, int> AvailableMaterials;
        public readonly RepairQuote PendingQuote;
        public readonly HashSet<string> CompletedIds;
        public RepairState(int availableEnergy, IDictionary<string, int> availableMaterials,
            RepairQuote pendingQuote, HashSet<string> completedIds)
        {
            AvailableEnergy = availableEnergy;
            AvailableMaterials = new Dictionary<string, int>(availableMaterials ?? new Dictionary<string, int>());
            PendingQuote = pendingQuote;
            CompletedIds = new HashSet<string>(completedIds ?? new HashSet<string>());
        }
    }
    public sealed class RepairResult
    {
        public readonly bool Ok; public readonly RepairError Error;
        public readonly RepairState State; public readonly RepairQuote Quote;
        public RepairResult(bool ok, RepairError error, RepairState state, RepairQuote quote) { Ok = ok; Error = error; State = state; Quote = quote; }
    }
    public static class RepairQuoteEngine
    {
        public static RepairResult CreatePreview(RepairState state, string requestId,
            ItemSnapshot item, RepairConfig config, int requestedPoints)
        {
            if (state == null || string.IsNullOrEmpty(requestId) || item == null || config == null ||
                string.IsNullOrEmpty(item.ItemKey) || config.EnergyPerPoint < 0 || state.AvailableEnergy < 0 || requestedPoints <= 0)
                return Fail(RepairError.InvalidInput, state);
            if (state.CompletedIds.Contains(requestId) || (state.PendingQuote != null && state.PendingQuote.RequestId == requestId))
                return Fail(RepairError.DuplicateRequest, state);
            if (state.PendingQuote != null) return Fail(RepairError.InvalidState, state);
            if (item.MaxDurability <= 0 || item.CurrentDurability < 0 || item.CurrentDurability > item.MaxDurability)
                return Fail(RepairError.InvalidInput, state);
            if (item.CurrentDurability == 0) return Fail(RepairError.ItemDestroyed, state);
            if (item.CurrentDurability == item.MaxDurability) return Fail(RepairError.AlreadyFull, state);
            int missing = item.MaxDurability - item.CurrentDurability;
            int delta = requestedPoints < missing ? requestedPoints : missing;
            long energyLong = (long)delta * (long)config.EnergyPerPoint;
            if (energyLong > int.MaxValue) return Fail(RepairError.ArithmeticOverflow, state);
            int energyNeed = (int)energyLong;
            if (state.AvailableEnergy < energyNeed) return Fail(RepairError.InsufficientEnergy, state);
            var reserved = new Dictionary<string, int>();
            for (int i = 0; i < config.Costs.Count; i++)
            {
                MaterialCost c = config.Costs[i];
                if (c == null || string.IsNullOrEmpty(c.ItemKey) || c.PerPoint < 0) return Fail(RepairError.InvalidInput, state);
                long needLong = (long)delta * (long)c.PerPoint;
                int prev = reserved.ContainsKey(c.ItemKey) ? reserved[c.ItemKey] : 0;
                if (needLong > int.MaxValue || (long)prev + needLong > int.MaxValue) return Fail(RepairError.ArithmeticOverflow, state);
                reserved[c.ItemKey] = prev + (int)needLong;
            }
            var nextMats = new Dictionary<string, int>(state.AvailableMaterials);
            foreach (KeyValuePair<string, int> kv in reserved)
            {
                int have = nextMats.ContainsKey(kv.Key) ? nextMats[kv.Key] : 0;
                if (have < kv.Value) return Fail(RepairError.InsufficientMaterial, state);
                nextMats[kv.Key] = have - kv.Value;
            }
            var quote = new RepairQuote(requestId, item.ItemKey, item.CurrentDurability,
                item.CurrentDurability + delta, energyNeed, reserved, RepairQuoteStatus.Pending);
            return new RepairResult(true, RepairError.None,
                new RepairState(state.AvailableEnergy - energyNeed, nextMats, quote, state.CompletedIds), quote);
        }
        public static RepairResult Confirm(RepairState state, string requestId)
        {
            if (state == null || string.IsNullOrEmpty(requestId)) return Fail(RepairError.InvalidInput, state);
            if (state.CompletedIds.Contains(requestId)) return Fail(RepairError.DuplicateRequest, state);
            RepairQuote p = state.PendingQuote;
            if (p == null || p.Status != RepairQuoteStatus.Pending || p.RequestId != requestId) return Fail(RepairError.InvalidState, state);
            var done = new RepairQuote(p.RequestId, p.ItemKey, p.BeforeDurability, p.AfterDurability,
                p.ReservedEnergy, new Dictionary<string, int>(p.ReservedMaterials), RepairQuoteStatus.Confirmed);
            var ids = new HashSet<string>(state.CompletedIds); ids.Add(requestId);
            return new RepairResult(true, RepairError.None,
                new RepairState(state.AvailableEnergy, state.AvailableMaterials, null, ids), done);
        }
        public static RepairResult Cancel(RepairState state, string requestId)
        {
            if (state == null || string.IsNullOrEmpty(requestId)) return Fail(RepairError.InvalidInput, state);
            RepairQuote p = state.PendingQuote;
            if (p == null || p.Status != RepairQuoteStatus.Pending || p.RequestId != requestId) return Fail(RepairError.InvalidState, state);
            if ((long)state.AvailableEnergy + (long)p.ReservedEnergy > int.MaxValue) return Fail(RepairError.ArithmeticOverflow, state);
            var nextMats = new Dictionary<string, int>(state.AvailableMaterials);
            foreach (KeyValuePair<string, int> kv in p.ReservedMaterials)
            {
                int have = nextMats.ContainsKey(kv.Key) ? nextMats[kv.Key] : 0;
                if ((long)have + (long)kv.Value > int.MaxValue) return Fail(RepairError.ArithmeticOverflow, state);
                nextMats[kv.Key] = have + kv.Value;
            }
            var cancelled = new RepairQuote(p.RequestId, p.ItemKey, p.BeforeDurability, p.AfterDurability,
                p.ReservedEnergy, new Dictionary<string, int>(p.ReservedMaterials), RepairQuoteStatus.Cancelled);
            return new RepairResult(true, RepairError.None,
                new RepairState(state.AvailableEnergy + p.ReservedEnergy, nextMats, null, state.CompletedIds), cancelled);
        }
        private static RepairResult Fail(RepairError err, RepairState state) { return new RepairResult(false, err, state, null); }
    }
}
