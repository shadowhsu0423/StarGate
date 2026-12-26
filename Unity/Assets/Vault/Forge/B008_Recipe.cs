using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public struct Amount
    {
        public readonly Item Item;
        public readonly int Count;
        public Amount(Item item, int count) { Item = item; Count = count; }
    }

    public sealed class Recipe
    {
        readonly Dictionary<Item,int> inputs;
        readonly Dictionary<Item,int> outputs;
        Recipe(Dictionary<Item,int> a, Dictionary<Item,int> b) { inputs = a; outputs = b; }

        static Dictionary<Item,int> Sum(Amount[] lines)
        {
            if (lines == null || lines.Length == 0) return null;
            var totals = new Dictionary<Item,int>();
            foreach (Amount line in lines)
            {
                if (line.Item == null || line.Count <= 0) return null;
                int n;
                totals.TryGetValue(line.Item, out n);
                if (line.Count > Int32.MaxValue - n) return null;
                totals[line.Item] = n + line.Count;
            }
            return totals;
        }

        public static Recipe Create(Amount[] cost, params Amount[] products)
        {
            var a = Sum(cost);
            var b = Sum(products);
            return a == null || b == null ? null : new Recipe(a,b);
        }

        public int Required(Item item)
        {
            int n;
            return item != null && inputs.TryGetValue(item,out n) ? n : 0;
        }

        internal bool Apply(Bag draft, int batches)
        {
            if (batches <= 0) return false;
            foreach (var pair in inputs)
                if (pair.Value > Int32.MaxValue / batches ||
                    !draft.Remove(pair.Key,pair.Value * batches)) return false;
            return Produce(draft,batches);
        }

        internal bool Produce(Bag draft, int batches)
        {
            if (batches <= 0) return false;
            foreach (var pair in outputs)
                if (pair.Value > Int32.MaxValue / batches ||
                    !draft.Add(pair.Key,pair.Value * batches)) return false;
            return true;
        }
    }
}
