using System;
using System.IO;
using StarGate.World;

class FieldPackTests
{
    static void Check(bool b){if(!b)throw new Exception("Field pack");}
    static void Main()
    {
        var g=new ValeGrid(true);
        Check(g.Pack.Count(2)==5&&g.Pack.Count(3)==2);
        Check(!g.Edit(128,96,96,8,4)&&g.Count==0);
        Check(g.Edit(128,96,96,8,2));
        var placed=g.Pack;
        Check(!g.Edit(128,96,96,8,3)&&g.Block(16,12,12)==2);
        Check(!g.Edit(128,96,96,16,2)&&!g.Edit(136,96,96,4,2));
        Check(!g.Edit(137,96,96,8,2)&&!g.Edit(136,96,96,8,0));
        Check(!g.Edit(136,96,96,8,2,1)&&!g.Edit(136,96,96,8,2,0,0,new byte[512]));
        Check(g.Pack==placed&&g.Pack.Count(2)==4&&g.Count==1);
        Check(g.Edit(136,96,96,8,2,0,0,null,true)&&g.Pack.Count(2)==3);
        g.Undo(); Check(g.Count==0&&g.Pack.Count(2)==5);
        Check(g.Edit(96,104,112,8,0)&&g.Pack.Count(4)==1);
        Check(g.Edit(128,96,96,8,4)&&g.Pack.Count(4)==0);
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".dat");
        try
        {
            var ordinary=new ValeGrid(true);
            var mining=new BlockWork();
            for(int i=0;i<17;i++)mining.Mine(ordinary,13,12,12,.08f);
            Check(ordinary.Block(13,12,12)==0&&ordinary.Pack.Count(4)==1);
            ordinary.Save(file);
            ordinary=ValeGrid.Load(file);
            Check(ordinary.Block(13,12,12)==0&&ordinary.Pack.Count(4)==1);
            Check(ordinary.Edit(104,96,96,8,3)&&ordinary.Edit(152,96,96,8,0));
            ordinary.Save(file);
            ordinary=ValeGrid.Load(file);
            Check(ordinary.Block(13,12,12)==3&&ordinary.Block(19,12,12)==0&&ordinary.Pack.Count(4)==2);
            g.Save(file);
            g=ValeGrid.Load(file);
            Check(g.Pack.Count(4)==0&&g.Block(16,12,12)==4&&g.Block(12,13,14)==0);
            Check(g.Edit(128,96,96,8,0)&&g.Pack.Count(4)==1);
            g.Save(file);
            Check(ValeGrid.Load(file+".previous").Pack.Count(4)==0);
            var bytes=File.ReadAllBytes(file);bytes[10]^=4;
            File.WriteAllBytes(file,bytes);
            bool refused=false;
            try{ValeGrid.Load(file);}catch(InvalidDataException){refused=true;}
            Check(refused);
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
        g=new ValeGrid(true);
        bool rejected=false;
        for(int z=0;z<12&&!rejected;z++)
        for(int x=10;x<23&&!rejected;x++)
        {
            byte b=g.Block(x,8,z);
            if(b==0)continue;
            var prev=g.Pack;
            if(!g.Edit(x*8,64,z*8,8,0))
            {
                rejected=true;
                Check(g.Block(x,8,z)==b&&g.Pack==prev&&g.LastError==InventoryError.Overweight);
            }
        }
        Check(rejected);
        Console.WriteLine("PASS resource conservation, backup, corruption, full bag and undo");
    }
}
