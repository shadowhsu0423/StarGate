using System;
namespace StarGate.World
{
    // Gameplay uses whole cells. The subcell format is internal to the terrain editor.
    public sealed class BlockWork
    {
        int target=-1;
        byte previous;
        public float Progress {get;private set;}
        public bool Strike {get;private set;}
        public static float Duration(byte material)
        {
            switch(material)
            {
                case 1:return .45f;
                case 2:return 1.05f;
                case 3:return .70f;
                case 4:return 1.30f;
                default:throw new ArgumentOutOfRangeException("material");
            }
        }
        public void Cancel(){target=-1;Progress=0;Strike=false;}
        public bool Mine(ValeGrid grid,int x,int y,int z,float seconds)
        {
            byte m=grid.Block(x,y,z);
            if(m<1||m>4||!ValeGrid.Valid(x*8,y*8,z*8,8,grid.Pack==null)||!(seconds>0))
            {Cancel();return false;}
            int key=ValeGrid.Key(x,y,z);
            bool first=target!=key||previous!=m;
            if(first){Progress=0;target=key;previous=m;}
            float duration=Duration(m)/(grid.Pack==null?1:grid.Pack.Speed(m));
            bool pick=grid.Pack!=null&&grid.Pack.ActivePick!=0;
            duration/=grid.RuneSpeed(m);
            duration/=grid.Guard.MiningFactor(x,y,z,m,pick);
            int beat=(int)(Progress*duration/.24f);
            // A long frame or app resume must never break a fresh block.
            Progress+=Math.Min(seconds,.08f)/duration;
            Strike=first||beat!=(int)(Progress*duration/.24f);
            if(Progress<.99999f)return false;
            Cancel();
            if(!grid.Edit(x*8,y*8,z*8,8,0))return false;
            grid.Guard.Mined(m,pick);
            grid.Wear(m);
            return true;
        }
        public static bool Attach(ValeGrid grid,int x,int y,int z,int dx,int dy,int dz,byte material,bool join)
        {
            if(material<1||material>4||dx< -1||dx>1||dy< -1||dy>1||dz< -1||dz>1||
                Math.Abs(dx)+Math.Abs(dy)+Math.Abs(dz)!=1)return false;
            byte support=grid.Block(x,y,z);
            if(support==0||support==ValeGrid.Mixed||grid.Block(x+dx,y+dy,z+dz)!=0)return false;
            return grid.Edit((x+dx)*8,(y+dy)*8,(z+dz)*8,8,material,0,0,null,join);
        }
    }
}
