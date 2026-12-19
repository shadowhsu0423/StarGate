using System;
using System.IO;
using StarGate.World;
class HighlandTests
{
    static void Assert(bool ok){if(!ok)throw new Exception("Hybrid regression");}
    static void Main()
    {
        var h=new Highlands();
        foreach(int x in new[]{-32,-1,0,31,32,63})
        foreach(int z in new[]{-32,-1,0,31,32,63})
        {
            int k=Highlands.Key(x,19,z);
            Assert(Highlands.X(k)==x && Highlands.Y(k)==19 && Highlands.Z(k)==z);
        }
        Assert(h.Brush(32,4,0,false));
        Assert(h.Sample(31,4,0)<0 && h.Sample(33,4,0)<0 && h.Sample(32,6,0)>0);
        Assert(h.Tile(32,4,0,true) && !h.Tile(32,4,0,true));
        Assert(h.Brush(32,4,0,true) && h.Sample(32,4,0)>0);
        Assert(!h.Tile(64,4,0,true));
        Assert(!h.Brush(double.NaN,3,5,true));
        for(int i=0;i<32;i++)h.Brush(0,i,32,false);
        Assert(h.Sample(0,0,32)>0 && h.Sample(0,31,32)<0);
        string path=Path.Combine("local",Guid.NewGuid()+".hybrid");
        h.Save(path);
        var copy=Highlands.Load(path);
        Assert(copy.Count==h.Count && copy.Tile(32,4,0,false));
        for(int x=-32;x<=64;x++)for(int z=-32;z<=64;z++)for(int y=0;y<=32;y++)
            Assert(copy.Sample(x,y,z)==h.Sample(x,y,z));
        Console.WriteLine("PASS tunnel, fill, foundation, grid and 310497 density samples");
    }
}
