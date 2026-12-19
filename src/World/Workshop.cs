using System.IO;
using System.Collections.Generic;
using StarGate.Proposals.RecipePlanner;
using StarGate.Proposals.Durability;
using StarGate.Proposals.G052;
namespace StarGate.World
{
    public enum CraftResult { Invalid, Missing, Full, NoDamage, Confirm, Protected, Done }
    public sealed partial class FieldPack
    {
        // Only the front pick can be worn. Spares are always new.
        readonly int[] life=new int[8];
        static readonly DurabilityConfig Rules=new DurabilityConfig(64,64);
        static readonly Dictionary<string,Recipe> Recipes=new Dictionary<string,Recipe>{
            {"part.handle",new Recipe("part.handle",2,new Dictionary<string,int>{{"block.redwood",1}})},
            {"tool.stone",new Recipe("tool.stone",1,new Dictionary<string,int>{{"part.handle",1},{"block.sandstone",2}})},
            {"tool.jade",new Recipe("tool.jade",1,new Dictionary<string,int>{{"part.handle",1},{"block.jade",1}})}
        };
        public static int MaxLife(int id){return id==6?12:id==7?24:0;}
        public int Life(int id){return life[id];}
        public int ActivePick {get{return counts[7]>0?7:counts[6]>0?6:0;}}
        public int Speed(byte block){return block==2||block==4?ActivePick==7?3:ActivePick==6?2:1:1;}
        DurabilityState State(int id)
        {
            int max=MaxLife(id);
            var fresh=DurabilityRules.Create(Rules,max,-1,false,false,0,true).State;
            return life[id]==max?fresh:DurabilityRules.ApplyDamage(Rules,fresh,max-life[id]).State;
        }
        FieldPack CopyWith(int[] data)
        {
            var next=new FieldPack(data);
            for(int i=6;i<=7;i++)if(counts[i]>0&&data[i]>0)next.life[i]=life[i];
            return next;
        }
        internal FieldPack WithToolsFrom(FieldPack now)
        {
            var data=(int[])counts.Clone();
            data[6]=now.counts[6];data[7]=now.counts[7];
            return now.CopyWith(data);
        }
        internal FieldPack Wear(byte block)
        {
            if(Speed(block)==1)return this;
            int id=ActivePick;
            var state=DurabilityRules.ApplyDamage(Rules,State(id),1).State;
            var data=(int[])counts.Clone();
            if(state.IsDestroyed)data[id]--;
            var next=CopyWith(data);
            next.life[id]=state.IsDestroyed&&data[id]>0?MaxLife(id):state.Current;
            return next;
        }
        // 5-7 produce goods. 8-9 repair the respective front pick.
        public CraftResult Plan(int action,int batches,bool confirm,out FieldPack next)
        {
            next=this;
            if(action<5||action>9||batches<1||batches>8||action>=8&&batches!=1)return CraftResult.Invalid;
            int id=action>=8?action-2:action;
            int[] data=(int[])counts.Clone();
            if(action>=8)
            {
                if(counts[id]==0)return CraftResult.Missing;
                if(life[id]==MaxLife(id))return CraftResult.NoDamage;
                if(--data[id==6?2:4]<0)return CraftResult.Missing;
            }
            else
            {
                var stock=new Dictionary<string,int>();
                for(int i=1;i<Items.Length;i++)if(counts[i]>0)stock.Add(Items[i].Key,counts[i]);
                int quantity=batches*(id==5?2:1);
                var plan=RecipePlanner.Plan(Items[id].Key,quantity,Recipes,stock,null,null);
                if(plan.Status!=PlanStatus.Ok)return plan.Status==PlanStatus.MissingMaterials?CraftResult.Missing:CraftResult.Invalid;
                for(int i=1;i<Items.Length;i++)
                {
                    int used,extra;
                    plan.Consumed.TryGetValue(Items[i].Key,out used);
                    plan.Surplus.TryGetValue(Items[i].Key,out extra);
                    data[i]+=extra-used;
                    if(data[i]<0)return CraftResult.Invalid;
                }
                data[id]+=quantity;
            }
            if(data[4]<counts[4])
            {
                var guard=new MaterialLockState(new MaterialLockConfig(2,2,true));
                if(guard.GetProtection(Items[4].Key,2)!=LockReason.None)
                {
                    if(batches!=1||counts[4]-data[4]!=1)return CraftResult.Protected;
                    if(!confirm)return CraftResult.Confirm;
                }
            }
            try {next=CopyWith(data);}
            catch(InvalidDataException){return CraftResult.Full;}
            if(action>=8)next.life[id]=DurabilityRules.Repair(Rules,State(id),MaxLife(id)-life[id]).State.Current;
            return CraftResult.Done;
        }
        internal void Write(BinaryWriter writer)
        {
            for(int i=1;i<Items.Length;i++)writer.Write(counts[i]);
            writer.Write(life[6]);writer.Write(life[7]);
        }
        internal static FieldPack Read(BinaryReader reader)
        {
            var data=new int[Items.Length];
            for(int i=1;i<data.Length;i++)data[i]=reader.ReadInt32();
            var pack=new FieldPack(data);
            for(int i=6;i<=7;i++)
            {
                int value=reader.ReadInt32();
                if(value<0||value>MaxLife(i)||(value==0)!=(data[i]==0))throw new InvalidDataException();
                pack.life[i]=value;
            }
            return pack;
        }
    }
}
