using System;

namespace StarGate.Proposals.G051
{
    public enum SplitError { None, InvalidInput, InvalidSlot, EmptySource, InvalidAmount, AlreadyActive, NotActive, ItemMismatch, TargetFull, Overflow }
    public struct ItemStack
    {
        public readonly string ItemId;
        public readonly int Count, MaxStack;
        public static readonly ItemStack Empty = new ItemStack(null, 0, 1);
        public bool IsEmpty { get { return Count == 0 || string.IsNullOrEmpty(ItemId); } }
        public ItemStack(string itemId, int count, int maxStack)
        {
            if (maxStack < 1) throw new ArgumentOutOfRangeException("maxStack");
            if (count < 0 || count > maxStack) throw new ArgumentOutOfRangeException("count");
            if (count > 0 && string.IsNullOrEmpty(itemId)) throw new ArgumentException("itemId");
            ItemId = count == 0 ? null : itemId; Count = count; MaxStack = maxStack;
        }
    }
    public sealed class SplitConfig
    {
        public readonly int MinSplitCount; public readonly bool HalfRoundUp;
        public static SplitConfig Default { get { return new SplitConfig(1, false); } }
        public SplitConfig(int minSplitCount, bool halfRoundUp)
        {
            if (minSplitCount < 1) throw new ArgumentOutOfRangeException("minSplitCount");
            MinSplitCount = minSplitCount; HalfRoundUp = halfRoundUp;
        }
    }
    public sealed class SplitState
    {
        private readonly ItemStack[] slots;
        public readonly bool IsSplitting; public readonly int SourceSlot; public readonly ItemStack Held;
        public int SlotCount { get { return slots.Length; } }
        public SplitState(ItemStack[] initialSlots) : this(initialSlots, false, -1, ItemStack.Empty) { }
        internal SplitState(ItemStack[] slots, bool isSplitting, int sourceSlot, ItemStack held)
        {
            if (slots == null) throw new ArgumentNullException("slots");
            this.slots = (ItemStack[])slots.Clone(); IsSplitting = isSplitting; SourceSlot = sourceSlot; Held = held;
        }
        public ItemStack GetSlot(int index) { return slots[index]; }
        internal ItemStack[] CloneSlots() { return (ItemStack[])slots.Clone(); }
        public long TotalCount(string itemId)
        {
            long sum = (!Held.IsEmpty && Held.ItemId == itemId) ? Held.Count : 0L;
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty && slots[i].ItemId == itemId) sum += slots[i].Count;
            return sum;
        }
    }
    public struct SplitResult
    {
        public readonly bool Success; public readonly SplitError Error; public readonly SplitState State; public readonly int MovedCount;
        public SplitResult(bool success, SplitError error, SplitState state, int movedCount)
        { Success = success; Error = error; State = state; MovedCount = movedCount; }
    }
    public static class StackSplit
    {
        public static SplitResult BeginSplit(SplitState state, int sourceSlot, int amount, SplitConfig config)
        {
            if (state == null || config == null) return Fail(state, SplitError.InvalidInput);
            if (state.IsSplitting) return Fail(state, SplitError.AlreadyActive);
            if (sourceSlot < 0 || sourceSlot >= state.SlotCount) return Fail(state, SplitError.InvalidSlot);
            ItemStack src = state.GetSlot(sourceSlot);
            if (src.IsEmpty) return Fail(state, SplitError.EmptySource);
            if (amount < config.MinSplitCount || amount > src.Count) return Fail(state, SplitError.InvalidAmount);
            ItemStack[] next = state.CloneSlots();
            next[sourceSlot] = new ItemStack(src.ItemId, src.Count - amount, src.MaxStack);
            return Ok(new SplitState(next, true, sourceSlot, new ItemStack(src.ItemId, amount, src.MaxStack)), amount);
        }
        public static SplitResult BeginHalfSplit(SplitState state, int sourceSlot, SplitConfig config)
        {
            if (state == null || config == null) return Fail(state, SplitError.InvalidInput);
            if (state.IsSplitting) return Fail(state, SplitError.AlreadyActive);
            if (sourceSlot < 0 || sourceSlot >= state.SlotCount) return Fail(state, SplitError.InvalidSlot);
            ItemStack src = state.GetSlot(sourceSlot);
            if (src.IsEmpty) return Fail(state, SplitError.EmptySource);
            int half = config.HalfRoundUp ? (int)(((long)src.Count + 1L) / 2L) : (src.Count / 2);
            return BeginSplit(state, sourceSlot, half, config);
        }
        public static SplitResult Cancel(SplitState state) { return state == null ? Fail(null, SplitError.InvalidInput) : !state.IsSplitting ? Fail(state, SplitError.NotActive) : CommitInternal(state, state.SourceSlot, true); }
        public static SplitResult CommitToSlot(SplitState state, int targetSlot) { return state == null ? Fail(null, SplitError.InvalidInput) : !state.IsSplitting ? Fail(state, SplitError.NotActive) : CommitInternal(state, targetSlot, false); }
        public static SplitResult MergeSlots(SplitState state, int fromSlot, int toSlot)
        {
            if (state == null) return Fail(null, SplitError.InvalidInput);
            if (state.IsSplitting) return Fail(state, SplitError.AlreadyActive);
            if (fromSlot < 0 || fromSlot >= state.SlotCount || toSlot < 0 || toSlot >= state.SlotCount || fromSlot == toSlot) return Fail(state, SplitError.InvalidSlot);
            ItemStack src = state.GetSlot(fromSlot);
            if (src.IsEmpty) return Fail(state, SplitError.EmptySource);
            ItemStack newDst, rem; int moved; SplitError err;
            if (!TryMerge(src, state.GetSlot(toSlot), out newDst, out rem, out moved, out err)) return Fail(state, err);
            ItemStack[] next = state.CloneSlots(); next[toSlot] = newDst; next[fromSlot] = rem;
            return Ok(new SplitState(next, false, -1, ItemStack.Empty), moved);
        }
        private static SplitResult CommitInternal(SplitState state, int targetSlot, bool requireFull)
        {
            if (targetSlot < 0 || targetSlot >= state.SlotCount) return Fail(state, SplitError.InvalidSlot);
            ItemStack newDst, rem; int moved; SplitError err;
            if (!TryMerge(state.Held, state.GetSlot(targetSlot), out newDst, out rem, out moved, out err)) return Fail(state, err);
            if (requireFull && !rem.IsEmpty) return Fail(state, SplitError.Overflow);
            ItemStack[] next = state.CloneSlots(); next[targetSlot] = newDst;
            bool active = !rem.IsEmpty;
            return Ok(new SplitState(next, active, active ? state.SourceSlot : -1, rem), moved);
        }
        private static bool TryMerge(ItemStack src, ItemStack dst, out ItemStack newDst, out ItemStack rem, out int moved, out SplitError err)
        {
            newDst = dst; rem = src; moved = 0; err = SplitError.None;
            if (dst.IsEmpty) { newDst = src; rem = ItemStack.Empty; moved = src.Count; return true; }
            if (dst.ItemId != src.ItemId) { err = SplitError.ItemMismatch; return false; }
            long space = (long)dst.MaxStack - (long)dst.Count;
            if (space <= 0L) { err = SplitError.TargetFull; return false; }
            long take = src.Count < space ? (long)src.Count : space;
            long sum = (long)dst.Count + take;
            if (sum > int.MaxValue || sum > dst.MaxStack) { err = SplitError.Overflow; return false; }
            newDst = new ItemStack(dst.ItemId, (int)sum, dst.MaxStack);
            rem = new ItemStack(src.ItemId, src.Count - (int)take, src.MaxStack);
            moved = (int)take; return true;
        }
        private static SplitResult Ok(SplitState s, int m) { return new SplitResult(true, SplitError.None, s, m); }
        private static SplitResult Fail(SplitState s, SplitError e) { return new SplitResult(false, e, s, 0); }
    }
}
