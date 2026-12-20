using System;
using System.IO;
using StarGate.World;
class ValleyEventsTests
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static Pulse Step(ValeGrid g,int ms)
    {
        return g.Guard.Tick(ms,4,true,true,10.5,12,12.5,g.TraceAt(10.5,12.5));
    }
    static void Main()
    {
        // G198 T01-02: cells x=9 through 11, exclude north and z=13.
        var g=new ValeGrid(true);
        Check(g.TraceAt(10,13)==TracePath.Outside&&g.TraceAt(10,20)==TracePath.Outside,"z");
        Check(g.TraceAt(8.99,12)==TracePath.Outside&&g.TraceAt(12,12)==TracePath.Outside,"x");
        Check(g.TraceAt(9,12)==TracePath.Live&&g.TraceAt(11.99,12)==TracePath.Live,"inclusive cells");
        Check(g.TraceAt(double.NaN,0)==TracePath.Outside,"NaN");
        Check(g.Edit(80,88,112,8,0)&&g.Edit(80,88,112,8,2),"replace");
        Check(g.TraceAt(10,12)==TracePath.Return,"stone");
        // T03-04: an air gap at impact beats a conductor.
        Step(g,1);
        for(int i=0;i<13;i++)Step(g,100);
        Check(g.Edit(80,88,120,8,0)&&Step(g,50)==Pulse.Severed,"late gap");
        Check(g.Guard.Resolve==3&&!g.Guard.Reflected,"safe");
        g.Undo();Check(g.TraceAt(10,12)==TracePath.Return,"restore");
        g.Undo();Check(g.TraceAt(10,12)==TracePath.Cut,"undo stone");
        g.Undo();Check(g.TraceAt(10,12)==TracePath.Live,"T06 undo");
        g.Guard.Reset();
        // T05 and T08: no stacking or direct damage and y matters.
        Check(g.Edit(80,96,112,8,2)&&g.TraceAt(10,12)==TracePath.Live,"above");
        g.Undo();
        for(int z=13;z<=15;z++)Check(g.Edit(80,88,z*8,8,0)&&g.Edit(80,88,z*8,8,2),"fill");
        Step(g,1);
        for(int i=0;i<13;i++)Step(g,100);
        Check(Step(g,50)==Pulse.Reflected&&g.Guard.Armour==3,"no automatic damage");
        for(int i=0;i<30;i++)Check(Step(g,100)==Pulse.None&&g.Guard.Reflected,"single extension");
        Check(g.Guard.Vulnerable&&Step(g,100)==Pulse.Aim&&!g.Guard.Reflected,"exact deadline");
        Check(g.Dammed&&!g.BellExposed&&g.Block(18,9,17)==4,"bell initial");
        Check(!g.DiscoverBell(),"submerged");
        Check(g.Edit(168,96,120,8,0)&&g.BellExposed,"open sluice");
        Check(g.DiscoverBell()&&!g.DiscoverBell(),"discover once");
        var path=Path.GetTempFileName();
        try
        {
            g.Save(path);var r=ValeGrid.Load(path);
            Check(r.BellDiscovered&&!r.DiscoverBell()&&r.BellExposed&&r.TraceAt(10,12)==TracePath.Return,"read terrain");
            Check(!r.Guard.Active&&r.Guard.Counter()==Pulse.None&&r.Guard.Armour==3,"T07 no replay");
            Check(r.Edit(168,96,120,8,3)&&!r.BellExposed,"close gate");
            r.Undo();Check(r.BellExposed&&r.BellDiscovered,"undo gate");
            var previous=SaveEnvelope.Unwrap(File.ReadAllBytes(path));
            previous[0]=4;previous[45]=4;
            File.WriteAllBytes(path,SaveEnvelope.Wrap(previous));
            var keeper=ValeGrid.Load(path);
            Check(keeper.Guard.Won&&keeper.Discovery==2&&!keeper.BellDiscovered,"C012");
            previous[45]=8;File.WriteAllBytes(path,SaveEnvelope.Wrap(previous));
            bool refused=false;
            try{ValeGrid.Load(path);}catch(InvalidDataException){refused=true;}
            Check(refused,"no new flags in legacy");
            Check(r.Edit(168,88,136,8,0)&&!r.BellExposed,"support");
        }
        finally{File.Delete(path);File.Delete(path+".previous");}
        Console.WriteLine("EVENTS_PASS");
    }
}
