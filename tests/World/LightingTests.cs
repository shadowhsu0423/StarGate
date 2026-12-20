using System;
using System.IO;
using StarGate.World;

class LightingTests
{
    static void Check(bool ok,string what){if(!ok){Console.WriteLine(what);throw new Exception(what);}}
    static void Run(ValeGrid g,int n)
    {
        for(int i=0;i<n;i++)g.TickLamps();
        var o=g.Lamps;
        Check(o.Pending<=5&&o.Stored>=0&&o.Produced<=20&&o.Stone>=0,"invariant");
    }
    static void Reject(string path,byte[] bytes,int field,byte value)
    {
        byte[] data=(byte[])bytes.Clone();data[data.Length-6+field]=value;
        File.WriteAllBytes(path,SaveEnvelope.Wrap(data));
        try{ValeGrid.Load(path);}catch(InvalidDataException){return;}
        throw new Exception("accepted invalid field "+field);
    }
    static void Main()
    {
        string path=Path.GetTempFileName();
        try
        {
            var g=new ValeGrid(true);
            Run(g,500);
            Check(!g.Lamps.Started&&g.Lamps.Produced==0&&!g.SupplyLamps(4),"idle");
            g.Save(path);Check(SaveEnvelope.Unwrap(File.ReadAllBytes(path))[0]==5,"basin format");
            g=ValeGrid.Load(path);
            Check(!g.HasCloak&&g.Lamps.Toggle(),"start");
            Run(g,500);
            Check(g.Lamps.Produced==5&&g.Lamps.Delivered==0,"blocked");
            for(int x=20;x<23;x++)Check(g.Edit(x*8,96,64,8,2),"deck");
            Run(g,2);
            Check(g.Edit(160,104,64,8,3)&&g.RoadGaps==1,"blocked overhead");
            Run(g,100);Check(g.Lamps.Step==2,"frozen");
            g.Lamps.Toggle();
            Check(g.Lamps.MoveStock(true)&&g.Lamps.MoveStock(true),"reserve");
            g.Save(path);g=ValeGrid.Load(path);
            Run(g,500);
            Check(g.Lamps.Paused&&g.Lamps.Held==2&&g.Lamps.Step==2&&g.Lamps.Stored==2,"resume exact");
            Check(g.Lamps.MoveStock(true)&&g.Lamps.MoveStock(true)&&!g.Lamps.MoveStock(true),"cargo protected");
            g.Lamps.Toggle();Run(g,100);
            g.Lamps.Toggle();Check(!g.Lamps.MoveStock(false),"full queue");
            Check(g.Edit(160,104,64,8,0),"unblock");
            g.Lamps.Toggle();Run(g,100);
            Check(g.Lamps.Produced==15&&g.Lamps.Delivered==11&&!g.HasCloak,"shortage");
            Check(!g.SupplyLamps(10)&&g.Pack.Count(2)==2,"stale price");
            Check(g.SupplyLamps(2)&&!g.SupplyLamps(2),"explicit supply");
            g.Undo();Check(g.Pack.Count(2)==0&&g.RoadGaps==0,"undo barrier");
            for(int x=9;x<17;x++)Check(g.Edit(x*8,80,80,8,0),"mine");
            Check(g.SupplyLamps(8)&&g.Pack.Count(2)==0,"final supply");
            Run(g,5);
            Check(g.Lamps.Produced==20&&!g.HasCloak,"no early award");
            Run(g,300);
            Check(g.Lamps.Delivered==16&&!g.Lamps.Complete,"held stock");
            Check(g.Edit(96,104,112,8,0)&&g.Edit(96,96,112,8,0)&&g.Discovery==2,"seal");
            g.Guard.Won=true;Check(g.HasCloak,"guard route");
            g.Lamps.Toggle();
            for(int i=0;i<4;i++)Check(g.Lamps.MoveStock(false),"return");
            Check(!g.Lamps.MoveStock(false),"no duplicate");
            g.Lamps.Toggle();Run(g,15);
            Check(g.Lamps.Delivered==19&&!g.Lamps.Complete,"last step");
            g.Save(path);g=ValeGrid.Load(path);Run(g,1000);
            Check(g.Guard.Won&&g.Lamps.Complete&&g.HasCloak&&!g.Lamps.Toggle(),"both marks");
            g.Guard.Won=false;
            g.Save(path);g=ValeGrid.Load(path);
            Check(g.HasCloak&&g.Lamps.Delivered==20&&g.Lamps.Wood==0&&g.Lamps.Stone==0,"industry route");
            byte[] data=SaveEnvelope.Unwrap(File.ReadAllBytes(path));
            Reject(path,data,0,1);Reject(path,data,1,21);Reject(path,data,2,10);
            Reject(path,data,3,1);Reject(path,data,4,1);Reject(path,data,4,4);Reject(path,data,5,8);
            Console.WriteLine("LIGHTING_PASS");
        }
        finally{File.Delete(path);File.Delete(path+".previous");}
    }
}
