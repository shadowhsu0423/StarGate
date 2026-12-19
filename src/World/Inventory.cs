// Gemini G010, reviewed for fixed material definitions in FieldPack.
using System;
using System.Collections.Generic;

namespace StarGate.World
{
    public enum InventoryError { None, InvalidInput, Overflow, Overweight, FullSlots, DuplicateInstance, NotFound, InsufficientCount }

    public struct ItemDef
    {
        public readonly string Key;
        public readonly int MaxStack;
        public readonly int UnitWeightGrams;
        public readonly bool IsUnique;

        public ItemDef(string key, int maxStack, int unitWeightGrams, bool isUnique)
        {
            Key = key;
            MaxStack = maxStack;
            UnitWeightGrams = unitWeightGrams;
            IsUnique = isUnique;
        }
    }

    public sealed class InventorySlot
    {
        public string Key { get; private set; }
        public int Count { get; internal set; }
        public int UnitWeightGrams { get; private set; }
        public string InstanceId { get; private set; }
        public bool IsUnique { get { return !string.IsNullOrEmpty(InstanceId); } }

        internal InventorySlot(string key, int count, int unitWeightGrams, string instanceId)
        {
            Key = key;
            Count = count;
            UnitWeightGrams = unitWeightGrams;
            InstanceId = instanceId;
        }
    }

    public sealed class Inventory
    {
        private readonly List<InventorySlot> slots = new List<InventorySlot>();
        private readonly HashSet<string> instanceIds = new HashSet<string>(StringComparer.Ordinal);
        public int MaxSlots { get; private set; }
        public long MaxWeightGrams { get; private set; }
        public long CurrentWeightGrams { get; private set; }
        public int UsedSlots { get { return slots.Count; } }
        public IList<InventorySlot> Slots { get { return slots.AsReadOnly(); } }

        public Inventory(int maxSlots, long maxWeightGrams)
        {
            if (maxSlots < 0) throw new ArgumentOutOfRangeException("maxSlots");
            if (maxWeightGrams < 0) throw new ArgumentOutOfRangeException("maxWeightGrams");
            MaxSlots = maxSlots;
            MaxWeightGrams = maxWeightGrams;
        }

        public InventoryError TryAdd(ItemDef def, int count, string instanceId)
        {
            if (string.IsNullOrEmpty(def.Key) || count <= 0 || def.UnitWeightGrams < 0) return InventoryError.InvalidInput;
            if (def.IsUnique)
            {
                if (def.MaxStack != 1 || count != 1 || string.IsNullOrEmpty(instanceId)) return InventoryError.InvalidInput;
                if (instanceIds.Contains(instanceId)) return InventoryError.DuplicateInstance;
            }
            else if (def.MaxStack < 1 || !string.IsNullOrEmpty(instanceId)) return InventoryError.InvalidInput;

            long nextWeight;
            try { nextWeight = checked(CurrentWeightGrams + checked((long)count * (long)def.UnitWeightGrams)); }
            catch (OverflowException) { return InventoryError.Overflow; }
            if (nextWeight > MaxWeightGrams) return InventoryError.Overweight;

            if (def.IsUnique)
            {
                if (slots.Count >= MaxSlots) return InventoryError.FullSlots;
                slots.Add(new InventorySlot(def.Key, 1, def.UnitWeightGrams, instanceId));
                instanceIds.Add(instanceId);
                CurrentWeightGrams = nextWeight;
                return InventoryError.None;
            }

            int remaining = count;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot s = slots[i];
                if (!s.IsUnique && s.Key == def.Key && s.UnitWeightGrams == def.UnitWeightGrams && s.Count < def.MaxStack)
                    remaining -= Math.Min(remaining, def.MaxStack - s.Count);
            }
            long needed = remaining == 0 ? 0L : ((long)remaining + def.MaxStack - 1L) / def.MaxStack;
            if ((long)slots.Count + needed > MaxSlots) return InventoryError.FullSlots;

            remaining = count;
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                InventorySlot s = slots[i];
                if (!s.IsUnique && s.Key == def.Key && s.UnitWeightGrams == def.UnitWeightGrams && s.Count < def.MaxStack)
                {
                    int take = Math.Min(remaining, def.MaxStack - s.Count);
                    s.Count += take;
                    remaining -= take;
                }
            }
            while (remaining > 0)
            {
                int take = Math.Min(remaining, def.MaxStack);
                slots.Add(new InventorySlot(def.Key, take, def.UnitWeightGrams, null));
                remaining -= take;
            }
            CurrentWeightGrams = nextWeight;
            return InventoryError.None;
        }

        public InventoryError TryRemove(string key, int count, string instanceId)
        {
            if (!string.IsNullOrEmpty(instanceId))
            {
                if (count != 1) return InventoryError.InvalidInput;
                for (int i = 0; i < slots.Count; i++)
                {
                    InventorySlot s = slots[i];
                    if (s.InstanceId == instanceId && (string.IsNullOrEmpty(key) || s.Key == key))
                    {
                        slots.RemoveAt(i);
                        instanceIds.Remove(instanceId);
                        CurrentWeightGrams -= s.UnitWeightGrams;
                        return InventoryError.None;
                    }
                }
                return InventoryError.NotFound;
            }
            if (string.IsNullOrEmpty(key) || count <= 0) return InventoryError.InvalidInput;
            long total = 0;
            for (int i = 0; i < slots.Count; i++)
                if (!slots[i].IsUnique && slots[i].Key == key) total += slots[i].Count;
            if (total < count) return InventoryError.InsufficientCount;
            int remaining = count;
            for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                InventorySlot s = slots[i];
                if (!s.IsUnique && s.Key == key)
                {
                    int take = Math.Min(remaining, s.Count);
                    s.Count -= take;
                    CurrentWeightGrams -= (long)take * s.UnitWeightGrams;
                    remaining -= take;
                    if (s.Count == 0) slots.RemoveAt(i);
                }
            }
            return InventoryError.None;
        }
    }
}
