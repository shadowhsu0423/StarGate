using System;
using System.IO;
using System.Collections.Generic;
namespace StarGate.World
{
    // 8 samples per metre in each axis. Only subdivided metres need a full array.
    public sealed partial class ValeGrid
    {
        const int Magic=0x45470101;
        public const byte Mixed=255;
        readonly byte[] cells=new byte[96*96*32];
        readonly Dictionary<int,byte[]> details=new Dictionary<int,byte[]>();
        readonly HashSet<int> changed=new HashSet<int>();
        readonly List<Stroke> history=new List<Stroke>();
        readonly byte[] initial;
        public int Count { get{return changed.Count;} }
        public static int Key(int x,int y,int z){return ((z+32)*96+x+32)*32+y;}
        public static int X(int k){return k/32%96-32;}
        public static int Z(int k){return k/3072-32;}
        public static bool Dock(int x,int y,int z){return (x==13||x==19)&&y==12&&z==12;}
        public Camp Camp {get;private set;}
        const int CampMagic=0x50410102;
        const int FieldMagic=0x50410101;
        readonly List<FieldPack> packHistory=new List<FieldPack>();
        public FieldPack Pack {get;private set;}
        public InventoryError LastError {get;private set;}
        public ValeGrid(bool gather=false,bool bridge=false)
        {
            Camp=new Camp(this);Arena=new Hunt();
            Lamps=new LampOrder();
            var hills=new Highlands();
            for(int z=-32;z<64;z++)
            for(int x=-32;x<64;x++)
            {
                double blend=Math.Min(1,Math.Max(0,(Math.Max(Math.Abs(x-16),Math.Abs(z-11))-7)*.2));
                int height=12+(int)Math.Round(hills.Sample(x,12,z)*blend);
                for(int y=0;y<height;y++)cells[Key(x,y,z)]=1;
                if(Dock(x,12,z))cells[Key(x,12,z)]=4;
            }
            if(gather)
            {
                Pack=new FieldPack(FieldPack.Starter());
                // Sandstone shelves under the meadow, with jade seams and timber caches.
                for(int x=-32;x<64;x++)
                for(int z=-32;z<64;z++)
                for(int y=1;y<=10;y++)
                    if(cells[Key(x,y,z)]==1)cells[Key(x,y,z)]=(byte)(((x*17+z*31+y*7)&31)==0?4:2);
                for(int i=0;i<5;i++)
                {
                    cells[Key(11+i%3,12,14+i/3)]=2;
                    cells[Key(20+i%3,12,14+i/3)]=3;
                }
                cells[Key(12,13,14)]=4;
                cells[Key(21,13,14)]=3;
            }
            if(bridge&&gather)BridgeTerrain();
            initial=(byte[])cells.Clone();
        }
        public byte Block(int x,int y,int z)
        {
            return x< -32||z< -32||x>=64||z>=64||y<0||y>=32?(byte)0:cells[Key(x,y,z)];
        }
        static int Index(int x,int y,int z){return (x&7)+8*(z&7)+64*(y&7);}
        public byte Read(int x,int y,int z)
        {
            byte b=Block(x>>3,y>>3,z>>3);
            return b==Mixed?details[Key(x>>3,y>>3,z>>3)][Index(x,y,z)]:b;
        }
        byte[] Snapshot(int k){return cells[k]==Mixed?details[k]:new byte[]{cells[k]};}
        void Set(int k,byte[] data)
        {
            byte b=data[0];
            for(int j=1;j<data.Length;j++)if(data[j]!=b){b=Mixed;break;}
            if(b==Mixed)details[k]=data;else details.Remove(k);
            cells[k]=b;
            if(initial[k]!=b)changed.Add(k);else changed.Remove(k);
        }
        public static bool Valid(int x,int y,int z,int s,bool protectDocks=true)
        {
            if(s<1||s>32||(s&(s-1))!=0||x< -256||x>512-s||z< -256||z>512-s||y<8||y>256-s)return false;
            if(x%s!=0||y%s!=0||z%s!=0)return false;
            if(!protectDocks)return true;
            for(int i=x>>3;i<=(x+s-1)>>3;i++)
            for(int j=y>>3;j<=(y+s-1)>>3;j++)
            for(int k=z>>3;k<=(z+s-1)>>3;k++)if(Dock(i,j,k))return false;
            return true;
        }
        public byte[] Copy(int x,int y,int z,int s)
        {
            if(!Valid(x,y,z,s,Pack==null))return null;
            var result=new byte[s*s*s];
            for(int n=0;n<result.Length;n++)result[n]=Read(x+n%s,y+n/s/s,z+n/s%s);
            return result;
        }
        // A stroke fills empty space only. Snapshots remain immutable for undo.
        public bool Edit(int x,int y,int z,int s,byte material,int shape=0,int turn=0,byte[] stamp=null,bool join=false)
        {
            LastError=InventoryError.None;
            if(Camp.Bound&&s==8&&material!=0&&Camp.Contains(x>>3,y>>3,z>>3))return false;
            if(Pack!=null&&(s!=8||shape!=0||stamp!=null))return false;
            if(!Valid(x,y,z,s,Pack==null)||material>4||shape<0||shape>2)return false;
            if(stamp!=null&&(stamp.Length!=s*s*s||Array.Exists(stamp,b=>b>4)))return false;
            var writes=new Dictionary<int,byte[]>();
            for(int j=0;j<s;j++)
            for(int k=0;k<s;k++)
            for(int i=0;i<s;i++)
            {
                int a=i,c=k;
                for(int t=0;t<(turn&3);t++){int tmp=a;a=c;c=s-1-tmp;}
                byte b=material;
                if(material!=0)
                {
                    if(Read(x+i,y+j,z+k)!=0)continue;
                    if(stamp!=null)b=stamp[(j*s+c)*s+a];
                    else if((shape==1&&j*2>=s)||(shape==2&&j>c))continue;
                    if(b==0)continue;
                }
                else if(Read(x+i,y+j,z+k)==0)continue;
                int key=Key((x+i)>>3,(y+j)>>3,(z+k)>>3);
                byte[] data;
                if(!writes.TryGetValue(key,out data))
                {
                    data=new byte[512];
                    if(cells[key]==Mixed)details[key].CopyTo(data,0);
                    else if(cells[key]!=0)for(int h=0;h<512;h++)data[h]=cells[key];
                    writes.Add(key,data);
                }
                data[Index(x+i,y+j,z+k)]=b;
            }
            if(writes.Count==0)return false;
            bool start=!join||history.Count==0;
            if(Pack!=null)
            {
                FieldPack next;
                LastError=Pack.Transfer(material==0?Block(x>>3,y>>3,z>>3):material,material==0,out next);
                if(LastError!=InventoryError.None)return false;
                if(start)packHistory.Add(Pack);
                if(packHistory.Count>24)packHistory.RemoveAt(0);
                Pack=next;
            }
            if(start)history.Add(new Stroke());
            if(history.Count>24)history.RemoveAt(0);
            var undo=history[history.Count-1];
            foreach(var pair in writes)
            {
                if(!undo.ContainsKey(pair.Key))
                {
                    undo.Add(pair.Key,Snapshot(pair.Key));
                    if(relaid.Contains(pair.Key))undo.Rebuilt.Add(pair.Key);
                }
                if(Pack!=null)
                {
                    relaid.Remove(pair.Key);
                    if(material!=0&&material==initial[pair.Key])relaid.Add(pair.Key);
                }
                Set(pair.Key,pair.Value);
            }
            Camp.CheckSupport();
            if((x>>3)==12&&(z>>3)==14)InspectSeal(Discovery);
            return true;
        }
        public IEnumerable<int> Undo()
        {
            if(history.Count==0)return new int[0];
            if(Pack!=null)
            {
                Pack=packHistory[history.Count-1].WithToolsFrom(Pack);
                packHistory.RemoveAt(history.Count-1);
                LastError=InventoryError.None;
            }
            var last=history[history.Count-1];
            history.RemoveAt(history.Count-1);
            foreach(var p in last)
            {
                Set(p.Key,p.Value);
                if(last.Rebuilt.Contains(p.Key))relaid.Add(p.Key);else relaid.Remove(p.Key);
            }
            InspectSeal(Discovery);
            Camp.CheckSupport();
            return last.Keys;
        }
        // Courier needs a full deck and one metre of air above it.
        public List<int> Route()
        {
            int home=Key(13,12,12),goal=Key(19,12,12);
            var parent=new Dictionary<int,int>();
            var queue=new Queue<int>();
            var path=new List<int>();
            if(Block(13,13,12)!=0)return path;
            queue.Enqueue(home);parent[home]=-1;
            int[] steps={32,-32,3072,-3072};
            while(queue.Count>0)
            {
                int k=queue.Dequeue();
                if(k==goal)
                {
                    for(;k>=0;k=parent[k])path.Add(k);
                    path.Reverse();break;
                }
                foreach(int d in steps)
                {
                    int n=k+d;
                    if(n<0||n>=cells.Length||Math.Abs(X(n)-X(k))>1||parent.ContainsKey(n))continue;
                    if(cells[n]<2||cells[n]>4||cells[n+1]!=0)continue;
                    parent[n]=k;queue.Enqueue(n);
                }
            }
            return path;
        }
        const int BasinMagic=0x50410105;
        const int DiscoveryMagic=0x50410104;
        const int CraftMagic=0x50410103;
        public CraftResult Craft(int action,int batches,bool confirm)
        {
            if(Pack==null)return CraftResult.Invalid;
            FieldPack next;
            var result=Pack.Plan(action,batches,confirm,out next);
            if(result==CraftResult.Done)
            {
                Pack=next;
                // Terrain undo cannot refund ingredients already spent.
                history.Clear();packHistory.Clear();
            }
            return result;
        }
        internal void Wear(byte block){if(Pack!=null)Pack=Pack.Wear(block);}
        public void Save(string path)
        {
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(var m=new MemoryStream())
            using(var w=new BinaryWriter(m))
            {
                if(BridgeMap)w.Write(BridgeMagic);
                if(Arena.Wins>0)w.Write(HuntMagic);
                w.Write(Pack!=null?(EchoPlan?GaleMagic:EchoSave?EchoMagic:Lamps.Started?LampMagic:BasinMagic):Camp.Bound?CampMagic:Magic);
                if(Pack!=null)
                {
                    w.Write((byte)(Camp.Bound?(Camp.Across?3:1):1));
                    w.Write(Camp.Bound?Key(Camp.Center.X,Camp.Center.Y,Camp.Center.Z):-1);
                    Pack.Write(w);
                    w.Write((byte)((BellDiscovered?8:0)|(Guard.Won&&Discovery==2?4:Discovery)));
                }
                else if(Camp.Bound)
                {
                    w.Write((byte)((Pack==null?0:1)+(Camp.Across?2:0)));
                    w.Write(Key(Camp.Center.X,Camp.Center.Y,Camp.Center.Z));
                }
                w.Write(Count);
                foreach(int k in changed)
                {
                    w.Write(k);w.Write(cells[k]);
                    if(cells[k]==Mixed)w.Write(details[k]);
                }
                if(Pack!=null&&EchoSave)WriteEcho(w);
                if(EchoPlan)WriteGale(w);
                if(Pack!=null&&Lamps.Started)Lamps.Write(w);
                if(Arena.Wins>0)Arena.Write(w);
                if(BridgeMap){w.Write(CartZ);w.Write((byte)(CargoTaken?1:0));}
                w.Flush();
                var packed=SaveEnvelope.Wrap(m.ToArray());
                using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))
                {file.Write(packed,0,packed.Length);file.Flush(true);}
            }
            Load(tmp);
            if(File.Exists(path))File.Replace(tmp,path,path+".previous");else File.Move(tmp,path);
        }
        public static ValeGrid Load(string path)
        {
            if(new FileInfo(path).Length>SaveEnvelope.MaxPayloadBytes+36)throw new InvalidDataException();
            ValeGrid grid;
            using(var r=new BinaryReader(new MemoryStream(SaveEnvelope.Unwrap(File.ReadAllBytes(path)))))
            {
                int version=r.ReadInt32();
                bool bridge=version==BridgeMagic;
                if(bridge)version=r.ReadInt32();
                bool huntSave=version==HuntMagic;
                if(huntSave)version=r.ReadInt32();
                bool lampSave=version==LampMagic;
                bool galeSave=version==GaleMagic;
                bool echoSave=galeSave||version==EchoMagic;
                bool basinSave=echoSave||lampSave||version==BasinMagic;
                bool discoverySave=version==DiscoveryMagic||basinSave;
                if(discoverySave)version=CraftMagic;
                if(version!=Magic&&version!=FieldMagic&&version!=CampMagic&&version!=CraftMagic)throw new InvalidDataException();
                int flags=version==CampMagic||version==CraftMagic?r.ReadByte():version==FieldMagic?1:0;
                int bed=version==CampMagic||version==CraftMagic?r.ReadInt32():-1;
                if(flags>3||version==CampMagic&&(bed<0||bed>=96*96*32))throw new InvalidDataException();
                grid=new ValeGrid((flags&1)!=0,bridge);
                if(bridge&&!grid.BridgeMap)throw new InvalidDataException();
                if(version==CraftMagic)
                {
                    if(grid.Pack==null||bed< -1||bed>=grid.cells.Length||bed==-1&&flags!=1)throw new InvalidDataException();
                    grid.Pack=FieldPack.Read(r);
                }
                int stage=discoverySave?r.ReadByte():0;
                if(basinSave)
                {
                    grid.BellDiscovered=(stage&8)!=0;
                    stage&=~8;
                }
                int[] amounts=FieldPack.Starter();
                int count=r.ReadInt32();
                if(count<0||count>grid.cells.Length)throw new InvalidDataException();
                for(int i=0;i<count;i++)
                {
                    int k=r.ReadInt32();byte b=r.ReadByte();
                    if(k<0||k>=grid.cells.Length||k%32==0||(version!=CraftMagic&&Dock(X(k),k%32,Z(k)))||grid.changed.Contains(k))throw new InvalidDataException();
                    var data=b==Mixed?r.ReadBytes(512):new byte[]{b};
                    if((b==Mixed&&data.Length!=512)||Array.Exists(data,v=>v>4))throw new InvalidDataException();
                    if(grid.Pack!=null)
                    {
                        // Only legacy saves infer inventory from terrain.
                        if(b==Mixed)throw new InvalidDataException();
                        if(version!=CraftMagic)
                        {
                            byte original=grid.initial[k];
                            if(original!=0)amounts[original]++;
                            if(b!=0)amounts[b]--;
                        }
                    }
                    grid.Set(k,data);
                    if(!grid.changed.Contains(k))throw new InvalidDataException();
                }
                if(grid.Pack!=null&&version!=CraftMagic)grid.Pack=new FieldPack(amounts);
                if(grid.Pack!=null)
                {
                    grid.Guard.Won=stage==4;
                    grid.RestoreDiscovery(stage==4?2:stage);
                }
                if(bed>=0&&!grid.Camp.Pitch(X(bed),bed%32,Z(bed),(flags&2)!=0))throw new InvalidDataException();
                if(echoSave)lampSave=grid.ReadEcho(r);
                if(galeSave)grid.ReadGale(r);
                else if(grid.EchoPlan)grid.RollRunes(EchoMagic); // Stable migration for C015.
                if(lampSave)grid.Lamps=LampOrder.Read(r);
                if(huntSave)
                {
                    if(!grid.Guard.Won||grid.Pack==null)throw new InvalidDataException();
                    grid.Arena=Hunt.Read(r);
                }
                if(bridge)grid.ReadCart(r);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
            }
            return grid;
        }
    }
}
