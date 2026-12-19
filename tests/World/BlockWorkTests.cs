using System;
using StarGate.World;
class BlockWorkTests
{
    static void Require(bool b,string detail){if(!b)throw new Exception(detail);}
    static void Main()
    {
        var grid=new ValeGrid();
        var work=new BlockWork();
        Require(!BlockWork.Attach(grid,16,15,12,0,1,0,2,false),"empty anchor");
        Require(!BlockWork.Attach(grid,16,11,12,1,1,0,2,false),"diagonal");
        Require(!BlockWork.Attach(grid,16,11,12,0,2,0,2,false),"gap");
        Require(!BlockWork.Attach(grid,16,11,12,0,-1,0,2,false),"occupied");
        Require(!BlockWork.Attach(grid,16,11,12,0,1,0,0,false),"dig via placement");
        Require(BlockWork.Attach(grid,16,11,12,0,1,0,2,false),"ground");
        Require(BlockWork.Attach(grid,16,12,12,1,0,0,3,true),"side");
        grid.Undo();
        Require(grid.Count==0,"stroke undo");
        Require(!BlockWork.Attach(grid,16,12,12,1,0,0,3,false),"removed anchor");
        Require(!work.Mine(grid,16,11,12,20)&&work.Strike,"stall");
        for(int i=0;i<6;i++)Require(!work.Mine(grid,16,11,12,.05f),"early");
        Require(!work.Mine(grid,15,11,12,.07f)&&work.Progress<.2f,"retarget");
        work.Cancel();
        Require(work.Progress==0&&grid.Count==0,"release");
        for(int i=0;i<100;i++)Require(!work.Mine(grid,13,12,12,.05f),"protected dock");
        for(byte mat=1;mat<=4;mat++)
        foreach(int fps in new[]{30,60,144})
        {
            Require(BlockWork.Attach(grid,16,11,12,0,1,0,mat,false),"place");
            int frames=1;
            while(!work.Mine(grid,16,12,12,1f/fps)&&frames<400)frames++;
            Require(Math.Abs((float)frames/fps-BlockWork.Duration(mat))<1.01f/fps,"duration");
            Require(grid.Count==0&&work.Progress==0,"removed exactly one");
        }
        Console.WriteLine("PASS anchor, cancel, retarget, delay, four materials at 30/60/144 fps");
    }
}
