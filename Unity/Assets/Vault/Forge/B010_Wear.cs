using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public static class Wear
    {
        // A default result denotes a destroyed unit.
        internal static bool Damage(Goods unit, int amount, out Goods result)
        {
            result = unit;
            if (unit.Type == null || amount <= 0 || unit.Life <= 0) return false;
            result = amount >= unit.Life ? default(Goods) :
                new Goods(unit.Type, unit.Life - amount, unit.Locked);
            return true;
        }

        public static bool Use(Bag bag, Goods unit, int amount, out Goods remaining)
        {
            remaining = unit;
            Goods after;
            if (bag == null || !Damage(unit,amount,out after)) return false;
            Bag draft = bag.Draft();
            if (!draft.Remove(unit) || (after.Type != null && !draft.Add(after))) return false;
            bag.Commit(draft);
            remaining = after;
            return true;
        }
    }
}
