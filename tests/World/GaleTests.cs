using System;
using System.IO;
using StarGate.World;

class GaleTests
{
    static void Check(bool ok,string msg){if(!ok){Console.WriteLine(msg);throw new Exception(msg);}}
    static void Main()
    {
        string file=Path.GetTempFileName();
        try
        {
            var g=new ValeGrid(true);
            g.Edit(168,96,120,8,0);g.Edit(176,96,136,8,2);g.Edit(184,96,136,8,2);
            Check(g.RingVault()==EchoResult.Opened&&g.ClaimEcho(file)==EchoResult.Claimed,"cache");
            Check(g.UnsealGale()==GaleResult.Locked&&g.Block(33,5,20)==4,"gate");
            var d=SaveEnvelope.Unwrap(File.ReadAllBytes(file));
            Array.Resize(ref d,d.Length-3);d[0]=7;File.WriteAllBytes(file,SaveEnvelope.Wrap(d));
            var legacy=ValeGrid.Load(file);
            Check(legacy.Primary!=legacy.Bonus&&legacy.Primary==ValeGrid.Load(file).Primary,"legacy");
            Check(g.Craft(7,1,true)==CraftResult.Done&&!g.GaleReady,"craft");
            g.Edit(264,40,160,8,0);
            for(int z=22;z<=24;z++)for(int y=7;y<=9;y++)g.Edit(248,y*8,z*8,8,0);
            Check(g.Camp.Pitch(31,7,23,false),"bed setup");
            Check(g.UnsealGale()==GaleResult.MoveBed&&!g.GaleOpen&&g.Block(31,6,23)!=0,"bed protected");
            g.Camp.Fold();
            byte wall=g.Block(35,6,23);
            Check(wall!=0&&g.Edit(280,48,184,8,0)&&g.Edit(280,48,184,8,wall),"rebuild");
            g.Save(file);g=ValeGrid.Load(file);
            Check(g.UnsealGale()==GaleResult.Open&&g.SealedVents==0,"open");
            Check(g.Block(35,6,23)==wall,"rebuilt wall");
            Check(g.InJet(0,32.5f,5.01f,22.5f)&&!g.InJet(0,32.5f,6,22.5f)&&!g.InJet(0,37,5,22),"jet");
            g.Edit(256,40,176,8,2);
            Check(g.WindEnd(0)==32&&!g.InJet(0,33,5,22),"cover");
            foreach(var change in g.Undo()){}
            Check(g.WindEnd(0)==37,"undo");
            g.Edit(240,40,176,8,2);g.Edit(240,32,192,8,0);
            Check(g.SealedVents==2&&g.TakeRunes(file,false)==GaleResult.Confirm&&!g.GaleSpent,"choice");
            g.Save(file);
            var other=ValeGrid.Load(file);
            try{g.TakeRunes(Path.Combine(file,"missing","bad"),true);throw new Exception("write");}
            catch(IOException){}
            Check(!g.GaleSpent&&g.TakeRunes(file,true)==GaleResult.Single&&g.Equipped(g.Primary)&&!g.Equipped(g.Bonus),"single");
            Check(ValeGrid.Load(file).TakeRunes(file,true)==GaleResult.Spent,"duplicate");
            other.Edit(240,40,208,8,2);
            Check(other.TakeRunes(file,false)==GaleResult.Double,"bonus");
            g=ValeGrid.Load(file);
            Check(g.Primary==other.Primary&&g.Bonus==other.Bonus&&g.Primary!=g.Bonus&&g.Equipped(g.Bonus)&&g.WindEnd(1)==30,"persist");
            Check(g.RuneSpeed(2)>1||g.RuneSpeed(4)>1,"buff");
            for(int i=0;i<24;i++)g.Wear(2);
            Check(!g.Equipped(g.Primary)&&g.RuneCount==2,"wear");
            d=SaveEnvelope.Unwrap(File.ReadAllBytes(file));d[d.Length-1]=4;File.WriteAllBytes(file,SaveEnvelope.Wrap(d));
            try{ValeGrid.Load(file);throw new Exception("stage");}catch(InvalidDataException){}
            Console.WriteLine("Gale PASS");
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
    }
}
