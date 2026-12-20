using System;
using System.Collections.Generic;
using System.IO;

namespace StarGate.World
{
    public enum EchoResult { Locked, BedInWay, Opened, AlreadyOpen, Full, Claimed, Empty }
    public sealed partial class ValeGrid
    {
        const int EchoMagic=0x50410107;
        // Matching the original material does not make a rebuilt wall natural again.
        readonly HashSet<int> relaid=new HashSet<int>();
        sealed class Stroke : Dictionary<int,byte[]>
        {
            public readonly HashSet<int> Rebuilt=new HashSet<int>();
        }
        public bool VaultOpen {get;private set;}
        public bool EchoPlan {get;private set;}
        public bool EchoPick {get{return EchoPlan&&Pack!=null&&Pack.ActivePick==7;}}
        public int EchoStones {get{return (Block(22,12,17)==2?1:0)+(Block(23,12,17)==2?1:0);}}
        public const int ChestX=33,ChestY=5,ChestZ=16;
        public static int StepTop(int x){return Math.Max(5,35-x);}
        static IEnumerable<int> Chamber()
        {
            // Two wide, six high over the stair so the player can jump back out.
            for(int x=24;x<=34;x++)
            {
                bool stair=x<30;
                for(int z=stair?16:14;z<=(stair?17:19);z++)
                for(int y=StepTop(x);y<StepTop(x)+(stair?6:5);y++)
                    yield return Key(x,y,z);
            }
        }
        bool Natural(int key)
        {
            return initial[key]!=0&&!changed.Contains(key)&&!relaid.Contains(key);
        }
        public EchoResult RingVault()
        {
            if(!BellExposed)return EchoResult.Locked;
            DiscoverBell();
            if(VaultOpen)return EchoResult.AlreadyOpen;
            if(EchoStones!=2)return EchoResult.Locked;
            foreach(int k in Chamber())
                if(Natural(k)&&Camp.Contains(X(k),k%32+1,Z(k)))return EchoResult.BedInWay;
            foreach(int k in Chamber())
                if(Natural(k))Set(k,new byte[]{0});
            VaultOpen=true;
            history.Clear();packHistory.Clear();
            return EchoResult.Opened;
        }
        public EchoResult ClaimEcho(string checkpoint)
        {
            if(!VaultOpen||Pack==null)return EchoResult.Locked;
            if(EchoPlan)return EchoResult.Empty;
            FieldPack before=Pack,stock=Pack;
            for(int i=0;i<4;i++)
            {
                FieldPack next;
                if(stock.Transfer(4,true,out next)!=InventoryError.None)return EchoResult.Full;
                stock=next;
            }
            Pack=stock;EchoPlan=true;RollRunes(Guid.NewGuid().GetHashCode());
            // The inventory and the single-use entitlement must reach disk together.
            try{Save(checkpoint);}
            catch{Pack=before;EchoPlan=false;Primary=Bonus=Rune.None;throw;}
            history.Clear();packHistory.Clear();
            return EchoResult.Claimed;
        }
        public int EchoOre(int x,int y,int z)
        {
            if(!EchoPick)return -1;
            int best=-1,dist=13*13+1;
            for(int i=Math.Max(-32,x-13);i<=Math.Min(63,x+13);i++)
            for(int j=Math.Max(-32,z-13);j<=Math.Min(63,z+13);j++)
            for(int h=Math.Max(1,y-13);h<=Math.Min(31,y+13);h++)
            {
                int k=Key(i,h,j);
                if(cells[k]!=4||!Natural(k))continue;
                int d=(i-x)*(i-x)+(j-z)*(j-z)+(h-y)*(h-y);
                if(d<dist){dist=d;best=k;}
            }
            return best;
        }
        bool EchoSave {get{return VaultOpen||relaid.Count>0;}}
        void WriteEcho(BinaryWriter w)
        {
            w.Write((byte)((VaultOpen?1:0)|(EchoPlan?2:0)|(Lamps.Started?4:0)));
            w.Write(relaid.Count);
            foreach(int key in relaid)w.Write(key);
        }
        bool ReadEcho(BinaryReader r)
        {
            int flags=r.ReadByte();
            VaultOpen=(flags&1)!=0;EchoPlan=(flags&2)!=0;
            int n=r.ReadInt32();
            if(flags>7||EchoPlan&&!VaultOpen||VaultOpen&&!BellDiscovered||n<0||n>cells.Length)
                throw new InvalidDataException("Invalid vault");
            for(int i=0;i<n;i++)
            {
                int k=r.ReadInt32();
                if(k<0||k>=cells.Length||k%32==0||!Natural(k))throw new InvalidDataException("Invalid rebuilt cell");
                relaid.Add(k);
            }
            return (flags&4)!=0;
        }
    }
}
