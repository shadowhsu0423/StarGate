using System.IO;
namespace StarGate.World
{
    // Fixed catalog. One mined cell yields exactly one construction unit.
    public sealed class FieldPack
    {
        static readonly ItemDef[] Items={
            new ItemDef(),new ItemDef("block.soil",16,400,false),
            new ItemDef("block.sandstone",16,800,false),
            new ItemDef("block.redwood",16,300,false),
            new ItemDef("block.jade",16,1000,false)
        };
        readonly Inventory bag=new Inventory(8,40000);
        readonly int[] counts;
        public int Slots {get{return bag.UsedSlots;}}
        public long Grams {get{return bag.CurrentWeightGrams;}}
        public int Count(byte mat){return counts[mat];}
        public static int[] Starter(){return new[]{0,0,5,2,0};}
        public FieldPack(int[] amounts)
        {
            counts=(int[])amounts.Clone();
            for(int i=1;i<=4;i++)
            {
                if(counts[i]==0)continue;
                if(bag.TryAdd(Items[i],counts[i],null)!=InventoryError.None)
                    throw new InvalidDataException("Invalid inventory balance");
            }
        }
        public InventoryError Transfer(byte mat,bool collect,out FieldPack next)
        {
            next=new FieldPack(counts);
            InventoryError result=collect?next.bag.TryAdd(Items[mat],1,null):
                next.bag.TryRemove(Items[mat].Key,1,null);
            if(result==InventoryError.None)next.counts[mat]+=collect?1:-1;
            return result;
        }
    }
}
