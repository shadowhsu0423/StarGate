using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public struct Goods
    {
        public readonly Item Type;
        public readonly int Life;
        public readonly bool Locked;
        internal Goods(Item type, int life, bool locked)
        {
            Type = type; Life = life; Locked = locked;
        }
        public static implicit operator Goods(Item type)
        {
            return new Goods(type, type == null ? 0 : type.Life, false);
        }
    }

    public sealed class Bag
    {
        public readonly Catalog Catalog;
        public readonly int Capacity;
        public int Used { get; private set; }
        Dictionary<Goods,int> stock = new Dictionary<Goods,int>();

        public Bag(Catalog catalog, int capacity)
        {
            if (catalog == null || capacity < 0) throw new ArgumentException("Invalid bag");
            Catalog = catalog; Capacity = capacity;
        }

        public int Count(Goods key)
        {
            int count;
            return stock.TryGetValue(key, out count) ? count : 0;
        }

        internal IEnumerable<Goods> Keys { get { return stock.Keys; } }

        static int Slots(int n, int size) { return n == 0 ? 0 : 1 + (n - 1) / size; }

        bool Set(Goods key, long next)
        {
            Item t = key.Type;
            if (t == null || Catalog.Find(t.Id) != t || next < 0 || next > Int32.MaxValue ||
                key.Life < 0 || key.Life > t.Life || (t.Life > 0 && key.Life == 0)) return false;
            long used = (long)Used - Slots(Count(key), t.Stack) + Slots((int)next, t.Stack);
            if (used > Capacity) return false;
            if (next == 0) stock.Remove(key);
            else stock[key] = (int)next;
            Used = (int)used;
            return true;
        }

        public bool Add(Goods key, int n = 1) { return n > 0 && Set(key, (long)Count(key) + n); }
        public bool Remove(Goods key, int n = 1) { return n > 0 && Set(key, (long)Count(key) - n); }

        internal Bag Draft()
        {
            Bag copy = new Bag(Catalog, Capacity);
            copy.Used = Used;
            copy.stock = new Dictionary<Goods,int>(stock);
            return copy;
        }

        // Only consume private drafts. No externally supplied callbacks.
        internal void Commit(Bag draft) { stock = draft.stock; Used = draft.Used; }
    }
}
