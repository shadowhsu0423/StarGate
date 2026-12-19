using System;
using System.IO;
using System.Collections.Generic;

namespace StarGate.World
{
    // Samples lie on integer grid corners. A positive value is inside solid earth.
    public sealed class Highlands
    {
        public const int Min=-32, Max=64, Top=32;
        const int Size=Max-Min+1, Magic=0x48470101;
        readonly short[] field=new short[Size*Size*(Top+1)];
        readonly short[] initial;
        readonly HashSet<int> delta=new HashSet<int>();
        readonly HashSet<int> tiles=new HashSet<int>();
        public int Count { get { return delta.Count+tiles.Count; } }
        public IEnumerable<int> Tiles { get { return tiles; } }
        public static int Key(int x,int y,int z) { return (x-Min + (z-Min)*Size)*(Top+1)+y; }
        public static int X(int k) { return k/(Top+1)%Size+Min; }
        public static int Y(int k) { return k%(Top+1); }
        public static int Z(int k) { return k/(Top+1)/Size+Min; }
        public static bool ValidTile(int x,int y,int z)
        {
            return x>=Min && x<Max && z>=Min && z<Max && y>=1 && y<Top;
        }
        public bool Tile(int x,int y,int z,bool add)
        {
            if (!ValidTile(x,y,z)) return false;
            int key=Key(x,y,z);
            return add ? tiles.Add(key) : tiles.Remove(key);
        }

        public Highlands()
        {
            for(int z=Min;z<=Max;z++)
            for(int x=Min;x<=Max;x++)
            {
                double valley=x-16-5*Math.Sin((z-8)*.105);
                double ridge=Math.Max(0,Math.Abs(valley)-7);
                double hills=1.3*Math.Cos(.19*x+.1*z)+.6*Math.Sin(.43*z-.14*x)
                    +2.4*Math.Cos(.105*z)+.22*Math.Sin(.55*(x+z));
                double height=10+Math.Min(14,ridge*(.33+.13*Math.Cos(.36*z)))+hills;
                height+=4*Math.Exp(-((x-16)*(x-16)+(z-6)*(z-6))/58.0);
                for(int y=0;y<=Top;y++) field[Key(x,y,z)]=Pack(height-y);
            }
            initial=(short[])field.Clone();
        }
        static short Pack(double v)
        {
            // Never place the isosurface exactly on a corner.
            int q=(int)Math.Round(Math.Max(-32,Math.Min(32,v))*256);
            return (short)(q==0 ? (v<0?-1:1) : q);
        }
        public float Sample(int x,int y,int z)
        {
            return field[Key(Math.Max(Min,Math.Min(Max,x)),Math.Max(0,Math.Min(Top,y)),Math.Max(Min,Math.Min(Max,z)))]/256f;
        }
        public bool Brush(double cx,double cy,double cz,bool fill)
        {
            if(!(cx>=Min-1 && cx<=Max+1 && cy>=-1 && cy<=Top+1 && cz>=Min-1 && cz<=Max+1))return false;
            bool changed=false;
            for(int z=Math.Max(Min,(int)Math.Floor(cz)-2);z<=Math.Min(Max,cz+2.5);z++)
            for(int x=Math.Max(Min,(int)Math.Floor(cx)-2);x<=Math.Min(Max,cx+2.5);x++)
            for(int y=Math.Max(1,(int)Math.Floor(cy)-2);y<=Math.Min(Top-1,cy+2.5);y++)
            {
                double r=Math.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy)+(z-cz)*(z-cz));
                if(r>2.5)continue;
                int k=Key(x,y,z);
                short sphere=Pack(1.65-r);
                short value=fill ? Math.Max(field[k],sphere) : Math.Min(field[k],(short)-sphere);
                if(value==field[k])continue;
                changed=true;
                field[k]=value;
                if(value==initial[k])delta.Remove(k);else delta.Add(k);
            }
            return changed;
        }

        public void Save(string path)
        {
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(var data=new MemoryStream())
            using(var w=new BinaryWriter(data))
            {
                w.Write(Magic);
                w.Write(delta.Count);
                foreach(int k in delta){w.Write(k);w.Write(field[k]);}
                w.Write(tiles.Count);
                foreach(int k in tiles)w.Write(k);
                w.Flush();
                var packed=SaveEnvelope.Wrap(data.ToArray());
                using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))
                {
                    file.Write(packed,0,packed.Length);
                    file.Flush(true);
                }
            }
            Load(tmp);
            if(File.Exists(path))File.Replace(tmp,path,path+".previous");else File.Move(tmp,path);
        }

        public static Highlands Load(string path)
        {
            if(new FileInfo(path).Length>SaveEnvelope.MaxPayloadBytes+36)throw new InvalidDataException();
            var h=new Highlands();
            using(var r=new BinaryReader(new MemoryStream(SaveEnvelope.Unwrap(File.ReadAllBytes(path)))))
            {
                if(r.ReadInt32()!=Magic)throw new InvalidDataException();
                int n=r.ReadInt32();
                if(n<0 || n>h.field.Length)throw new InvalidDataException();
                for(int i=0;i<n;i++)
                {
                    int k=r.ReadInt32();
                    short v=r.ReadInt16();
                    if(k<0 || k>=h.field.Length || Y(k)==0 || Y(k)==Top || v==0 ||
                       v < -8192 || v>8192 || !h.delta.Add(k))throw new InvalidDataException();
                    h.field[k]=v;
                }
                n=r.ReadInt32();
                if(n<0 || n>h.field.Length || r.BaseStream.Position+4L*n!=r.BaseStream.Length)throw new InvalidDataException();
                for(int i=0;i<n;i++)
                {
                    int k=r.ReadInt32();
                    if(k<0 || k>=h.field.Length || !h.Tile(X(k),Y(k),Z(k),true))throw new InvalidDataException();
                }
            }
            return h;
        }
    }
}
