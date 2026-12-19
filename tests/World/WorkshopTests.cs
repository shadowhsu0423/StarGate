using System;
using System.Linq;
using System.IO;
using StarGate.World;

class WorkshopTests
{
    static void Check(bool pass,string why){if(!pass)throw new Exception(why);}
    static void Mine(ValeGrid g)
    {
        var work=new BlockWork();
        for(int j=0;j<7;j++)if(work.Mine(g,16,12,12,.08f))return;
        throw new Exception("pick speed");
    }
    static void Main()
    {
        var g=new ValeGrid(true);
        FieldPack before=g.Pack,next;
        Check(g.Craft(6,3,false)==CraftResult.Missing&&g.Pack==before,"no partial");
        Check(g.Craft(6,2,false)==CraftResult.Done&&g.Pack.Count(2)==1&&g.Pack.Count(3)==1&&g.Pack.Count(5)==0&&g.Pack.Count(6)==2,"batch");
        var full=new FieldPack(new[]{0,0,5,2,0,0,6,0});
        Check(full.Plan(6,1,false,out next)==CraftResult.Full&&next==full,"full");
        var rare=new FieldPack(new[]{0,0,0,1,2,0,0,0});
        Check(rare.Plan(7,2,true,out next)==CraftResult.Protected&&next==rare,"locked");
        Check(rare.Plan(7,1,false,out next)==CraftResult.Confirm&&next==rare,"ask");
        Check(rare.Plan(7,1,true,out next)==CraftResult.Done&&next.Count(4)==1&&next.Life(7)==24,"jade");
        var damaged=next.Wear(4);
        Check(damaged.Plan(9,1,false,out next)==CraftResult.Confirm&&next==damaged,"repair confirmation");
        Check(damaged.Plan(9,1,true,out next)==CraftResult.Done&&next.Life(7)==24&&next.Count(4)==0,"jade repair");
        var spare=g.Pack;
        for(int n=0;n<12;n++)spare=spare.Wear(2);
        Check(spare.Count(6)==1&&spare.Life(6)==12&&spare.Wear(1)==spare,"spare");
        g=new ValeGrid(true);
        Check(g.Edit(128,96,96,8,2)&&g.Craft(6,1,false)==CraftResult.Done&&g.Pack.Count(5)==1&&!g.Undo().Any(),"boundary");
        Mine(g);
        Check(g.Pack.Life(6)==11&&g.Pack.Count(2)==3,"wear");
        string file=Path.GetTempFileName();
        try
        {
            g.Save(file);
            g=ValeGrid.Load(file);
            Check(g.Pack.Life(6)==11&&g.Pack.Count(2)==3&&g.Pack.Count(5)==1,"restore");
            Check(g.Craft(8,1,false)==CraftResult.Done&&g.Pack.Life(6)==12&&g.Pack.Count(2)==2,"repair");
            Check(g.Craft(8,1,false)==CraftResult.NoDamage&&g.Pack.Count(2)==2,"no waste");
            Check(g.Edit(128,96,96,8,2),"place");
            for(int i=0;i<12;i++){Mine(g);g.Undo();}
            Check(g.Pack.Count(6)==0&&g.Pack.Life(6)==0&&g.Pack.Count(2)==1,"no resurrection");
            g.Save(file);
            Check(ValeGrid.Load(file).Pack.Count(6)==0,"destroyed after load");
            var invalid=SaveEnvelope.Unwrap(File.ReadAllBytes(file));
            // Header 9 bytes, seven counts, then durability. Valid checksum, impossible tool.
            invalid[37]=1;
            File.WriteAllBytes(file,SaveEnvelope.Wrap(invalid));
            bool rejected=false;
            try{ValeGrid.Load(file);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"impossible save");
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream))
            {
                w.Write(0x50410101);w.Write(1);w.Write(ValeGrid.Key(16,12,12));w.Write((byte)2);
                File.WriteAllBytes(file,SaveEnvelope.Wrap(stream.ToArray()));
            }
            Check(ValeGrid.Load(file).Pack.Count(2)==4,"legacy");
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream))
            {
                w.Write(0x50410102);w.Write((byte)1);w.Write(ValeGrid.Key(14,12,10));w.Write(0);
                File.WriteAllBytes(file,SaveEnvelope.Wrap(stream.ToArray()));
            }
            var migrated=ValeGrid.Load(file);
            Check(migrated.Camp.Bound&&migrated.Craft(6,1,false)==CraftResult.Done,"camp legacy");
            migrated.Save(file);
            var roundTrip=ValeGrid.Load(file);
            Check(roundTrip.Camp.Bound&&roundTrip.Pack.Count(2)==3&&roundTrip.Pack.Count(6)==1,"camp migration");
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
        Console.WriteLine("WORKSHOP_PASS");
    }
}
