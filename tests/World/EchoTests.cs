using System;
using System.IO;
using StarGate.World;

class EchoTests
{
    static void Check(bool ok,string what){if(!ok){Console.WriteLine(what);throw new Exception(what);}}
    static void Place(ValeGrid g,int x,int y,int z,byte mat)
    {
        Check(g.Edit(x*8,y*8,z*8,8,mat),"edit "+x+" "+y+" "+z);
    }
    static void Main()
    {
        string file=Path.GetTempFileName();
        try
        {
            var g=new ValeGrid(true);
            Check(g.RingVault()==EchoResult.Locked&&g.ClaimEcho(file)==EchoResult.Locked,"sealed");
            Place(g,21,12,15,0);
            Check(g.RingVault()==EchoResult.Locked&&g.BellDiscovered,"early ring");
            Place(g,22,12,17,2);Place(g,23,12,17,3);
            Check(g.EchoStones==1&&g.RingVault()==EchoResult.Locked,"wrong material");
            g.Save(file);g=ValeGrid.Load(file);
            Check(g.EchoStones==1&&!g.VaultOpen,"legacy");
            Place(g,23,12,17,0);Place(g,23,12,17,2);
            Check(g.Camp.Pitch(24,12,16,false),"bed");
            Check(g.RingVault()==EchoResult.BedInWay&&g.Block(24,11,16)!=0&&g.Camp.Bound,"bed protected");
            g.Camp.Fold();
            byte wall=g.Block(30,7,14);
            Place(g,30,7,14,0);Place(g,30,7,14,wall);
            Place(g,29,8,16,0);Place(g,29,8,16,3);
            g.Lamps.Toggle();g.TickLamps();
            g.Save(file);g=ValeGrid.Load(file);
            Check(!g.VaultOpen&&g.Lamps.Produced==1,"not automatic");
            Check(g.RingVault()==EchoResult.Opened&&g.RingVault()==EchoResult.AlreadyOpen,"unlock once");
            Check(g.Block(30,7,14)==wall&&g.Block(29,8,16)==3,"preserve walls");
            for(int x=24;x<=33;x++)
            {
                int y=ValeGrid.StepTop(x);
                Check(g.Block(x,y-1,17)>0,"floor");
                for(int i=0;i<4;i++)Check(g.Block(x,y+i,17)==0,"headroom");
            }
            g.Save(file);g=ValeGrid.Load(file);g.Undo();
            Check(g.VaultOpen&&!g.EchoPlan,"unclaimed");
            int n=g.Pack.Count(4);
            bool failed=false;
            try{g.ClaimEcho(Path.Combine(file,"missing","world.dat"));}catch(IOException){failed=true;}
            Check(failed&&!g.EchoPlan&&g.Pack.Count(4)==n,"write rollback");
            Check(g.ClaimEcho(file)==EchoResult.Claimed,"loot");
            g=ValeGrid.Load(file);
            Check(g.EchoPlan&&g.Pack.Count(4)==n+4&&g.ClaimEcho(file)==EchoResult.Empty,"once");
            Place(g,22,12,17,0);Place(g,21,12,15,3);
            Check(g.VaultOpen&&g.EchoPlan&&g.Lamps.Started,"gate closed");
            Check(g.Craft(7,1,true)==CraftResult.Done&&g.EchoPick,"blueprint");
            int key=g.EchoOre(33,5,16);
            Check(key>=0,"find jade");
            int a=ValeGrid.X(key),b=key%32,c=ValeGrid.Z(key);
            Place(g,a,b,c,0);Place(g,a,b,c,4);
            Check(g.EchoOre(a,b,c)!=key,"no user jade");
            g.Save(file);var loaded=ValeGrid.Load(file);
            Check(loaded.EchoOre(a,b,c)!=key&&loaded.EchoPick,"persist origin");
            g.Undo();g.Undo();Check(g.EchoOre(a,b,c)==key,"undo origin");
            var old=new ValeGrid(true);
            old.Lamps.Toggle();old.TickLamps();
            Place(old,21,12,15,0);Place(old,22,12,17,2);
            old.Save(file);
            Check(SaveEnvelope.Unwrap(File.ReadAllBytes(file))[0]==6,"C014 layout");
            old=ValeGrid.Load(file);
            Place(old,23,12,17,2);
            Check(old.RingVault()==EchoResult.Opened&&old.ClaimEcho(file)==EchoResult.Claimed,"upgrade from C014");
            old=ValeGrid.Load(file);
            Check(old.EchoPlan&&old.BellDiscovered&&old.Lamps.Pending==1,"no lost order");
            int jade=old.Pack.Count(4);
            for(int i=0;i<20;i++)
            {
                Check(old.RingVault()==EchoResult.AlreadyOpen&&old.ClaimEcho(file)==EchoResult.Empty,"spam");
                Check(old.Pack.Count(4)==jade,"no duplication");
            }
            Check(old.Craft(7,1,true)==CraftResult.Done,"craft");
            for(int i=0;i<24;i++)old.Wear(2);
            Check(old.EchoPlan&&!old.EchoPick&&old.EchoOre(33,5,16)<0,"worn pick");
            Check(old.Craft(7,1,true)==CraftResult.Done&&old.EchoPick,"rebuilt pick");
            var full=new ValeGrid(true);
            Place(full,21,12,15,0);Place(full,22,12,17,2);Place(full,23,12,17,2);
            Check(full.RingVault()==EchoResult.Opened,"full test");
            for(int i=0;i<42;i++)Place(full,i,6,8,0);
            n=full.Pack.Count(4);
            Check(full.ClaimEcho(file)==EchoResult.Full&&!full.EchoPlan&&full.Pack.Count(4)==n,"full atomic");
            for(int i=0;i<6;i++)Place(full,i,6,8,2);
            Check(full.ClaimEcho(file)==EchoResult.Claimed,"retry");
            var data=SaveEnvelope.Unwrap(File.ReadAllBytes(file));
            data[45]=0;File.WriteAllBytes(file,SaveEnvelope.Wrap(data));
            bool invalid=false;
            try{ValeGrid.Load(file);}catch(InvalidDataException){invalid=true;}
            Check(invalid,"discovery required");
            Console.WriteLine("ECHO_PASS");
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
    }
}
