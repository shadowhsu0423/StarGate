using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public sealed class Salvage
    {
        readonly Item source;
        readonly Recipe products;
        Salvage(Item item, Recipe plan) { source = item; products = plan; }

        public static Salvage Define(Item item, params Amount[] yields)
        {
            Recipe plan = Recipe.Create(new[]{new Amount(item,1)},yields);
            return plan == null ? null : new Salvage(item,plan);
        }

        public bool Try(Bag bag, Goods unit)
        {
            if (bag == null || unit.Type != source || !ItemLock.CanSalvage(unit)) return false;
            Bag draft = bag.Draft();
            if (!draft.Remove(unit) || !products.Produce(draft,1)) return false;
            bag.Commit(draft);
            return true;
        }
    }
}
