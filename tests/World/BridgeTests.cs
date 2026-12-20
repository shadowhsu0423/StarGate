using System;
using System.IO;
using StarGate.World;
class BridgeTests
{
    static void Check(bool b,string name){if(!b){Console.WriteLine(name);throw new Exception(name);}}
    static CartState Step(ValeGrid g){return g.AdvanceCart(.08f,16.5f,12,8.5f);}
    public static void Main()
    {
        var g=new ValeGrid(true,true);
        Check(Step(g)==CartState.Gap&&g.CartZ==7.2f,"missing");
        Check(BlockWork.Attach(g,16,11,4,0,0,1,2,false),"stone");
        Check(g.AdvanceCart(1,16.5f,12,6.4f)==CartState.Player&&g.CartZ==7.2f,"player");
        Check(Step(g)==CartState.Moving,"start");
        g.Edit(128,88,40,8,0);
        float before=g.CartZ;
        Check(Step(g)==CartState.Gap&&before==g.CartZ,"brake");
        g.Edit(128,88,40,8,3);g.Edit(128,96,32,8,3);
        Check(Step(g)==CartState.Obstacle,"wall");
        g.Edit(128,96,32,8,0);
        string f=Path.GetTempFileName();
        try
        {
            g.Save(f);g=ValeGrid.Load(f);
            Check(g.BridgeMap&&g.CartZ==before&&!g.TakeCargo(f),"resume");
            for(int i=0;i<80;i++)Step(g);
            Check(Step(g)==CartState.Ready,"arrive");
            int stock=g.Pack.Count(4);
            try{g.TakeCargo(Path.Combine(f,"missing","test"));throw new Exception("failure");}catch(IOException){}
            Check(g.Pack.Count(4)==stock&&!g.CargoTaken,"rollback");
            Check(g.TakeCargo(f)&&!g.TakeCargo(f),"once");
            g=ValeGrid.Load(f);
            Check(Step(g)==CartState.Done&&g.Pack.Count(4)==stock+1&&!g.TakeCargo(f),"persist");
            var old=new ValeGrid(true);old.Save(f);
            Check(!ValeGrid.Load(f).BridgeMap,"legacy");
            Console.WriteLine("Bridge PASS");
        }
        finally{File.Delete(f);File.Delete(f+".previous");}
    }
}
