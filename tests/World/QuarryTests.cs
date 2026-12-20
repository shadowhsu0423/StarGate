using System;
using System.IO;
using StarGate.World;
class QuarryTests
{
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static Pulse Cycle(Quarry g,bool exposed,bool inside)
    {
        for(int i=0;i<21&&!g.Warning;i++)g.Tick(100,4,true,false,0,0,0);
        Check(g.Warning&&g.Counter()==Pulse.None,"armour");
        for(int i=0;i<13;i++)Check(g.Tick(100,4,exposed,inside,10,12,16)==Pulse.None,"early hit");
        return g.Tick(50,4,exposed,inside,10,12,16);
    }
    static void Main()
    {
        var w=new ValeGrid(true);
        Check(w.Edit(96,104,112,8,0)&&w.Edit(96,96,112,8,0)&&w.Discovery==2,"ruin");
        var g=w.Guard;
        Check(g.Tick(100,9,true,true,0,0,0)==Pulse.None&&!g.Active,"range");
        for(int i=0;i<2;i++)Check(Cycle(g,true,true)==Pulse.Hit&&!g.Vulnerable,"shake");
        Check(Cycle(g,true,true)==Pulse.Repelled&&g.Resolve==3&&g.Armour==3,"return");
        Check(Cycle(g,false,true)==Pulse.Cover&&g.Resolve==3&&g.MiningFactor(10,10,16,4,false)==1,"wall");
        Check(g.Counter()==Pulse.Strike&&g.Counter()==Pulse.None,"latch");
        for(int i=0;i<36;i++)g.Tick(100,12,false,false,0,0,0);
        Check(g.Armour==3&&!g.Active,"retreat");
        for(int i=0;i<3;i++)
        {
            Check(Cycle(g,true,false)==Pulse.Dodge&&g.Resolve==3,"dodge");
            Check(g.MiningFactor(10,10,16,4,false)==2&&g.MiningFactor(18,10,16,4,false)==1,"shock");
            Check(g.Counter()==(i==2?Pulse.Won:Pulse.Strike),"strike");
        }
        Check(g.Won&&g.Counter()==Pulse.None&&!g.Active,"one victory");
        string file=Path.GetTempFileName();
        try
        {
            w.Save(file);w=ValeGrid.Load(file);g=w.Guard;
            Check(g.Won&&g.Tick(100,1,true,true,0,0,0)==Pulse.None,"save");
            g.Mined(2,false);g.Mined(1,true);Check(g.Charge==0,"tool");
            g.Mined(2,true);g.Mined(4,true);
            Check(g.MiningFactor(0,0,0,4,true)==2&&g.MiningFactor(0,0,0,1,true)==1,"bonus");
            g.Mined(4,true);Check(g.Charge==0,"spend");
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
        Console.WriteLine("QUARRY_PASS");
    }
}
