using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public sealed class Item
    {
        public readonly string Id, Slot, Material;
        public readonly int Stack, Life;
        internal Item(string id, int stack, int life, string slot, string material)
        {
            Id = id; Stack = stack; Life = life; Slot = slot; Material = material;
        }
    }

    // Share a catalog across the session. Definitions compare by identity.
    public sealed class Catalog
    {
        readonly Dictionary<string, Item> items = new Dictionary<string, Item>(StringComparer.Ordinal);

        public static bool Valid(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 64 || id[0] < 'a' || id[0] > 'z') return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }

        public Item Define(string id, int stack, int life = 0, string slot = null, string material = null)
        {
            if (!Valid(id) || items.ContainsKey(id) || stack <= 0 || life < 0 ||
                ((life > 0 || slot != null) && stack != 1) ||
                (slot != null && !Valid(slot)) || (material != null && !Valid(material))) return null;
            Item item = new Item(id, stack, life, slot, material);
            items.Add(id, item);
            return item;
        }

        public Item Find(string id)
        {
            Item result;
            return id != null && items.TryGetValue(id, out result) ? result : null;
        }
    }
}
