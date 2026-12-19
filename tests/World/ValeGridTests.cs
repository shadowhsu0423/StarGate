using System;
using System.IO;
using StarGate.World;
class ValeGridTests
{
    static void Check(bool ok){if(!ok)throw new Exception("ValeGrid check failed");}
    static void Main()
    {
        var g=new ValeGrid();
        Check(!g.Edit(104,96,96,8,0));
        Check(g.Route().Count==0);
        for(int i=14;i<19;i++)Check(g.Edit(i*8,96,96,8,2,0,0,null,i>14));
        Check(g.Route().Count==7);
        for(int i=15;i<=17;i++)Check(g.Edit(i*8,96,104,8,3));
        Check(g.Edit(128,96,96,8,0)&&g.Route().Count==9);
        Check(g.Edit(128,104,104,1,4)&&g.Route().Count==0);
        g.Undo();Check(g.Route().Count==9);
        g.Undo();Check(g.Route().Count==7);
        for(int i=0;i<4;i++)g.Undo();
        Check(g.Count==0);
        Check(g.Edit(-8,240,-8,8,3,2));
        Check(g.Read(-8,247,-8)==0&&g.Read(-1,247,-1)==3);
        var stamp=g.Copy(-8,240,-8,8);
        Check(g.Edit(0,240,0,8,2,0,1,stamp));
        Check(g.Read(0,247,0)==3&&g.Read(7,247,7)==0);
        Check(!g.Edit(0,0,0,1,0));
        Check(!g.Edit(-257,112,8,1,0));
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".dat");
        try
        {
            g.Save(file);var copy=ValeGrid.Load(file);
            Check(copy.Count==2&&copy.Read(0,247,0)==3&&copy.Read(-1,247,-1)==3);
            copy.Save(file);Check(ValeGrid.Load(file+".previous").Count==2);
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
    }
}
