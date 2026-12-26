using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public sealed class Equipment
    {
        readonly Bag bag;
        readonly Dictionary<string,Goods> slots = new Dictionary<string,Goods>(StringComparer.Ordinal);

        public Equipment(Bag inventory)
        {
            if (inventory == null) throw new ArgumentNullException("inventory");
            bag = inventory;
        }

        public Goods At(string slot)
        {
            Goods unit;
            return slot != null && slots.TryGetValue(slot,out unit) ? unit : default(Goods);
        }

        public bool Equip(string slot, Goods next)
        {
            if (slot == null || next.Type == null || slot != next.Type.Slot) return false;
            Goods old = At(slot);
            Bag draft = bag.Draft();
            if (!draft.Remove(next) || (old.Type != null && !draft.Add(old))) return false;
            bag.Commit(draft);
            slots[slot] = next;
            return true;
        }

        public bool Return(string slot)
        {
            Goods old = At(slot);
            if (old.Type == null || !bag.Add(old)) return false;
            slots.Remove(slot);
            return true;
        }

        public bool Use(string slot, int damage)
        {
            Goods next;
            if (!Wear.Damage(At(slot),damage,out next)) return false;
            if (next.Type == null) slots.Remove(slot);
            else slots[slot] = next;
            return true;
        }
    }
}
