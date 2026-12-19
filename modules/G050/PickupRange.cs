using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G050
{
    public enum PickupStatus { Success, InvalidInput, ItemNotFound, AlreadyClaimed, OutOfRange, Occluded, InventoryFull, DuplicateRequest }
    public struct Vec3 { public readonly double X, Y, Z; public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; } public bool IsFinite() { return !double.IsNaN(X) && !double.IsInfinity(X) && !double.IsNaN(Y) && !double.IsInfinity(Y) && !double.IsNaN(Z) && !double.IsInfinity(Z); } }
    public struct Aabb { public readonly Vec3 Min, Max; public Aabb(Vec3 min, Vec3 max) { Min = min; Max = max; } }
    public struct PickupConfig { public readonly double MaxRange; public readonly int MaxSlots, MaxStackPerSlot; public PickupConfig(double maxRange, int maxSlots, int maxStackPerSlot) { MaxRange = maxRange; MaxSlots = maxSlots; MaxStackPerSlot = maxStackPerSlot; } }
    public struct ItemStack { public readonly string ItemKey; public readonly int Count; public ItemStack(string itemKey, int count) { ItemKey = itemKey; Count = count; } }
    public struct WorldItem { public readonly int ItemId; public readonly ItemStack Stack; public readonly Vec3 Position; public readonly bool Claimed; public WorldItem(int itemId, ItemStack stack, Vec3 position, bool claimed) { ItemId = itemId; Stack = stack; Position = position; Claimed = claimed; } }
    public struct PickupRequest { public readonly string RequestId, PlayerId; public readonly int ItemId; public readonly Vec3 PlayerPos; public readonly long Tick; public PickupRequest(string requestId, string playerId, int itemId, Vec3 playerPos, long tick) { RequestId = requestId; PlayerId = playerId; ItemId = itemId; PlayerPos = playerPos; Tick = tick; } }
    public sealed class PickupOutcome { public readonly string RequestId, PlayerId; public readonly int ItemId; public readonly PickupStatus Status; public PickupOutcome(string requestId, string playerId, int itemId, PickupStatus status) { RequestId = requestId; PlayerId = playerId; ItemId = itemId; Status = status; } }
    public sealed class PickupWorldState { public readonly Dictionary<int, WorldItem> Items; public readonly Dictionary<string, List<ItemStack>> Inventories; public readonly HashSet<string> ProcessedRequests; public PickupWorldState(Dictionary<int, WorldItem> items, Dictionary<string, List<ItemStack>> inventories, HashSet<string> processedRequests) { Items = items; Inventories = inventories; ProcessedRequests = processedRequests; } }
    public sealed class BatchResult { public readonly PickupWorldState NextState; public readonly List<PickupOutcome> Outcomes; public BatchResult(PickupWorldState nextState, List<PickupOutcome> outcomes) { NextState = nextState; Outcomes = outcomes; } }

    public static class PickupRange
    {
        public static BatchResult ResolveBatch(PickupWorldState state, IList<PickupRequest> requests, IList<Aabb> blockers, PickupConfig config)
        {
            var next = CloneState(state);
            var outcomes = new List<PickupOutcome>();
            if (state == null || requests == null || !IsValidConfig(config)) { outcomes.Add(new PickupOutcome(string.Empty, string.Empty, 0, PickupStatus.InvalidInput)); return new BatchResult(next, outcomes); }
            var ordered = new List<PickupRequest>(requests);
            ordered.Sort(delegate(PickupRequest a, PickupRequest b) { return CompareRequests(a, b, next.Items); });
            for (int i = 0; i < ordered.Count; i++)
            {
                PickupRequest req = ordered[i];
                outcomes.Add(new PickupOutcome(req.RequestId ?? string.Empty, req.PlayerId ?? string.Empty, req.ItemId, TryApplyOne(next, req, blockers, config)));
            }
            return new BatchResult(next, outcomes);
        }

        private static PickupStatus TryApplyOne(PickupWorldState st, PickupRequest req, IList<Aabb> blockers, PickupConfig cfg)
        {
            if (string.IsNullOrEmpty(req.RequestId) || string.IsNullOrEmpty(req.PlayerId) || !req.PlayerPos.IsFinite()) return PickupStatus.InvalidInput;
            if (st.ProcessedRequests.Contains(req.RequestId)) return PickupStatus.DuplicateRequest;
            WorldItem item;
            if (!st.Items.TryGetValue(req.ItemId, out item)) return PickupStatus.ItemNotFound;
            if (string.IsNullOrEmpty(item.Stack.ItemKey) || item.Stack.Count <= 0 || !item.Position.IsFinite()) return PickupStatus.InvalidInput;
            if (item.Claimed) return PickupStatus.AlreadyClaimed;
            double d2 = DistSq(req.PlayerPos, item.Position);
            if (double.IsNaN(d2) || double.IsInfinity(d2) || d2 > cfg.MaxRange * cfg.MaxRange) return PickupStatus.OutOfRange;
            if (IsOccluded(req.PlayerPos, item.Position, blockers)) return PickupStatus.Occluded;
            List<ItemStack> inv, updated;
            if (!st.Inventories.TryGetValue(req.PlayerId, out inv)) inv = new List<ItemStack>();
            if (!TryAddAtomic(inv, item.Stack, cfg, out updated)) return PickupStatus.InventoryFull;
            st.Inventories[req.PlayerId] = updated;
            st.Items[req.ItemId] = new WorldItem(item.ItemId, item.Stack, item.Position, true);
            st.ProcessedRequests.Add(req.RequestId);
            return PickupStatus.Success;
        }

        private static bool TryAddAtomic(List<ItemStack> inv, ItemStack add, PickupConfig cfg, out List<ItemStack> result)
        {
            result = null;
            if (inv.Count > cfg.MaxSlots) return false;
            var copy = new List<ItemStack>(inv);
            long rem = add.Count;
            for (int i = 0; i < copy.Count; i++)
            {
                if (copy[i].Count < 0 || copy[i].Count > cfg.MaxStackPerSlot) return false;
                if (rem > 0 && string.Equals(copy[i].ItemKey, add.ItemKey, StringComparison.Ordinal))
                {
                    long space = (long)cfg.MaxStackPerSlot - copy[i].Count, take = rem < space ? rem : space;
                    copy[i] = new ItemStack(copy[i].ItemKey, (int)(copy[i].Count + take));
                    rem -= take;
                }
            }
            while (rem > 0 && copy.Count < cfg.MaxSlots)
            {
                long take = rem < cfg.MaxStackPerSlot ? rem : cfg.MaxStackPerSlot;
                copy.Add(new ItemStack(add.ItemKey, (int)take));
                rem -= take;
            }
            if (rem > 0) return false;
            result = copy;
            return true;
        }

        private static bool IsOccluded(Vec3 a, Vec3 b, IList<Aabb> blockers)
        {
            if (blockers == null) return false;
            for (int i = 0; i < blockers.Count; i++) if (SegmentHitsAabb(a, b, blockers[i])) return true;
            return false;
        }

        private static bool SegmentHitsAabb(Vec3 a, Vec3 b, Aabb box)
        {
            if (!box.Min.IsFinite() || !box.Max.IsFinite() || box.Min.X > box.Max.X || box.Min.Y > box.Max.Y || box.Min.Z > box.Max.Z) return false;
            double tMin = 0.0, tMax = 1.0;
            return ClipAxis(a.X, b.X - a.X, box.Min.X, box.Max.X, ref tMin, ref tMax) && ClipAxis(a.Y, b.Y - a.Y, box.Min.Y, box.Max.Y, ref tMin, ref tMax) && ClipAxis(a.Z, b.Z - a.Z, box.Min.Z, box.Max.Z, ref tMin, ref tMax);
        }

        private static bool ClipAxis(double o, double d, double min, double max, ref double tMin, ref double tMax)
        {
            if (Math.Abs(d) < 1e-12) return o >= min && o <= max;
            double t1 = (min - o) / d, t2 = (max - o) / d;
            if (t1 > t2) { double tmp = t1; t1 = t2; t2 = tmp; }
            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            return tMin <= tMax;
        }

        private static bool IsValidConfig(PickupConfig c) { return !double.IsNaN(c.MaxRange) && !double.IsInfinity(c.MaxRange) && c.MaxRange > 0.0 && !double.IsInfinity(c.MaxRange * c.MaxRange) && c.MaxSlots >= 0 && c.MaxStackPerSlot > 0; }
        private static double DistSq(Vec3 a, Vec3 b) { double dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z; return dx * dx + dy * dy + dz * dz; }
        private static double SafeDistSq(PickupRequest r, Dictionary<int, WorldItem> items) { WorldItem it; if (!r.PlayerPos.IsFinite() || !items.TryGetValue(r.ItemId, out it) || !it.Position.IsFinite()) return double.PositiveInfinity; double d2 = DistSq(r.PlayerPos, it.Position); return double.IsNaN(d2) ? double.PositiveInfinity : d2; }
        private static int CompareRequests(PickupRequest a, PickupRequest b, Dictionary<int, WorldItem> items) { int c = a.Tick.CompareTo(b.Tick); if (c != 0) return c; c = SafeDistSq(a, items).CompareTo(SafeDistSq(b, items)); if (c != 0) return c; c = string.CompareOrdinal(a.PlayerId ?? string.Empty, b.PlayerId ?? string.Empty); return c != 0 ? c : string.CompareOrdinal(a.RequestId ?? string.Empty, b.RequestId ?? string.Empty); }
        private static PickupWorldState CloneState(PickupWorldState s) { var it = new Dictionary<int, WorldItem>(); var iv = new Dictionary<string, List<ItemStack>>(); var pr = new HashSet<string>(); if (s != null) { if (s.Items != null) foreach (var kv in s.Items) it[kv.Key] = kv.Value; if (s.Inventories != null) foreach (var kv in s.Inventories) iv[kv.Key] = kv.Value != null ? new List<ItemStack>(kv.Value) : new List<ItemStack>(); if (s.ProcessedRequests != null) foreach (var id in s.ProcessedRequests) pr.Add(id); } return new PickupWorldState(it, iv, pr); }
    }
}
