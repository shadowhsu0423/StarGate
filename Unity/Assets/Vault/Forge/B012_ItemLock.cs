using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public static class ItemLock
    {
        public static bool CanSalvage(Goods unit)
        {
            return unit.Type != null && !unit.Locked;
        }

        // Toggle one unit. Splitting a full stack can require a spare slot.
        public static bool Set(Bag bag, Goods unit, bool locked, out Goods result)
        {
            result = unit;
            if (bag == null || unit.Type == null || bag.Count(unit)==0) return false;
            if (unit.Locked == locked) return true;
            Goods next = new Goods(unit.Type,unit.Life,locked);
            Bag draft = bag.Draft();
            if (!draft.Remove(unit) || !draft.Add(next)) return false;
            bag.Commit(draft);
            result = next;
            return true;
        }
    }
}
