using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public static class Workbench
    {
        public static bool Craft(Bag bag, Recipe recipe, int batches = 1)
        {
            if (bag == null || recipe == null) return false;
            var draft = bag.Draft();
            if (!recipe.Apply(draft,batches)) return false;
            bag.Commit(draft);
            return true;
        }
    }
}
