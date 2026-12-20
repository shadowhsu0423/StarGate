using System;
using System.IO;

namespace StarGate.World
{
    // One order, one carrier. The head of the queue stays counted until arrival.
    public sealed class LampOrder
    {
        public const int Target=20, Capacity=5, Steps=4;
        public bool Started {get;private set;}
        public bool Paused {get;private set;}
        public int Produced {get;private set;}
        public int Delivered {get;private set;}
        public int Held {get;private set;}
        public int Step {get;private set;}
        public int Supplied {get;private set;}
        public int Pending {get{return Produced-Delivered-Held;}}
        public int Stored {get{return Pending-(Step>0?1:0);}}
        public int Stone {get{return 30+Supplied-2*Produced;}}
        public int Wood {get{return Target-Produced;}}
        public bool Complete {get{return Delivered==Target;}}
        public bool Toggle()
        {
            if(Complete)return false;
            Paused=Started&&!Paused;
            Started=true;
            return true;
        }
        public bool MoveStock(bool take)
        {
            if(!Paused)return false;
            if(take?Stored<=0:Held<=0||Pending>=Capacity)return false;
            Held+=take?1:-1;
            return true;
        }
        internal void Supply(int amount){Supplied+=amount;}
        internal void Tick(bool clear)
        {
            if(!Started||Paused||Complete)return;
            if(Pending<Capacity&&Wood>0&&Stone>=2)Produced++;
            if(clear&&Pending>0&&++Step==Steps){Step=0;Delivered++;}
        }
        internal void Write(BinaryWriter w)
        {
            w.Write((byte)(Paused?1:0));
            w.Write((byte)Produced);w.Write((byte)Delivered);
            w.Write((byte)Held);w.Write((byte)Step);w.Write((byte)Supplied);
        }
        internal static LampOrder Read(BinaryReader r)
        {
            int pause=r.ReadByte();
            var o=new LampOrder { Started=true,Paused=pause==1,Produced=r.ReadByte(),
                Delivered=r.ReadByte(),Held=r.ReadByte(),Step=r.ReadByte(),Supplied=r.ReadByte() };
            if(pause>1||o.Produced>Target||o.Stored<0||o.Pending>Capacity||o.Step>=Steps||
                o.Supplied>10||o.Supplied%2!=0||o.Stone<0||o.Complete&&o.Paused)
                throw new InvalidDataException("Invalid lamp order");
            return o;
        }
    }

    public sealed partial class ValeGrid
    {
        const int LampMagic=0x50410106;
        public LampOrder Lamps {get;private set;}
        public bool HasCloak {get{return Guard.Won||Lamps.Complete;}}
        public const int ForgeX=19, ForgeY=12, ForgeZ=8;
        public bool RoadTile(int x)
        {
            return Block(x,ForgeY,ForgeZ)!=0&&Block(x,ForgeY+1,ForgeZ)==0;
        }
        public int RoadGaps
        {
            get
            {
                int gaps=0;
                for(int i=1;i<LampOrder.Steps;i++)if(!RoadTile(ForgeX+i))gaps++;
                return gaps;
            }
        }
        public void TickLamps(){if(Pack!=null&&Lamps.Started)Lamps.Tick(RoadGaps==0);}
        public int SupplyCost
        {
            get{return Pack==null||!Lamps.Started?0:Math.Min(10-Lamps.Supplied,Pack.Count(2)/2*2);}
        }
        public bool SupplyLamps(int confirmed)
        {
            if(confirmed<=0||confirmed!=SupplyCost)return false;
            var stock=Pack;
            for(int i=0;i<confirmed;i++)
            {
                FieldPack next;
                if(stock.Transfer(2,false,out next)!=InventoryError.None)return false;
                stock=next;
            }
            Pack=stock;
            Lamps.Supply(confirmed);
            history.Clear();packHistory.Clear();
            return true;
        }
    }
}
