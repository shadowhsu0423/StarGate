using System;
using System.IO;
namespace StarGate.World
{
    public enum CartState { Gap, Obstacle, Player, Moving, Ready, Done }
    public sealed partial class ValeGrid
    {
        const int BridgeMagic=0x5041010a;
        public bool BridgeMap {get;private set;}
        public float CartZ {get;private set;}
        public bool CargoTaken {get;private set;}
        public bool Arrived {get{return BridgeMap&&CartZ<=2.5f;}}
        void BridgeTerrain()
        {
            BridgeMap=true;CartZ=7.2f;
            for(int x=11;x<=21;x++)
            for(int z=0;z<=7;z++)
            {
                bool trench=z>=4&&z<=6;
                for(int y=12;y<32;y++)cells[Key(x,y,z)]=0;
                cells[Key(x,10,z)]=2;
                cells[Key(x,11,z)]=(byte)(trench?0:1);
                if(x==16&&z>=2&&z!=5)cells[Key(x,11,z)]=3;
            }
        }
        public CartState AdvanceCart(float seconds,float x,float y,float z)
        {
            if(!BridgeMap||CargoTaken)return CartState.Done;
            if(Arrived)return CartState.Ready;
            if(float.IsNaN(seconds)||seconds<0)throw new ArgumentOutOfRangeException();
            float next=Math.Max(2.5f,CartZ-Math.Min(.08f,seconds)*1.65f);
            // Scan all remaining track, including the wheels. Brake before entering any gap.
            for(int cell=2;cell<=(int)(CartZ+.36f);cell++)
            {
                if(Block(16,11,cell)==0)return CartState.Gap;
                if(Block(16,12,cell)!=0||Block(16,13,cell)!=0||Camp.Contains(16,12,cell))return CartState.Obstacle;
            }
            if(Math.Abs(x-16.5f)<.94f&&y<13.24f&&y+3>12&&z>=next-.91f&&z<=CartZ+.91f)return CartState.Player;
            CartZ=next;
            return Arrived?CartState.Ready:CartState.Moving;
        }
        public bool TakeCargo(string path)
        {
            if(!Arrived||CargoTaken)return false;
            FieldPack old=Pack,next;
            if(Pack.Transfer(4,true,out next)!=InventoryError.None)return false;
            CargoTaken=true;Pack=next;
            try{Save(path);}catch{Pack=old;CargoTaken=false;throw;}
            history.Clear();packHistory.Clear();
            return true;
        }
        void ReadCart(BinaryReader r)
        {
            CartZ=r.ReadSingle();int taken=r.ReadByte();
            if(float.IsNaN(CartZ)||CartZ<2.5f||CartZ>7.2f||taken>1||(taken==1&&!Arrived))throw new InvalidDataException();
            CargoTaken=taken==1;
        }
    }
}
