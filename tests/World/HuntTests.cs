using System;
using System.IO;
using StarGate.World;
class HuntTests
{
    static void Check(bool v,string msg){if(!v){Console.WriteLine(msg);throw new Exception(msg);}}
    static HuntEvent Wait(Hunt h,bool wall,float y,float d)
    {
        HuntEvent ev=HuntEvent.None;
        for(int i=0;i<18&&ev==HuntEvent.None;i++)ev=h.Tick(100,wall,y,d);
        return ev;
    }
    static void Win(ValeGrid g,int roll)
    {
        Check(g.Challenge(roll)&&!g.Challenge(0),"start");
        Hunt h=g.Arena;
        for(int n=0;n<10&&h.Phase!=HuntPhase.Down;n++)
        {
            Check(h.Strike()==HuntEvent.None,"early");
            Check(Wait(h,n==0,n==0?12:13,n==0?0:5)==HuntEvent.Miss,"evade");
            h.Strike();
        }
        Check(h.Phase==HuntPhase.Down,"break");
    }
    static void Main()
    {
        string f=Path.GetTempFileName();
        try
        {
            var g=new ValeGrid(true);
            Check(!g.Challenge(0),"locked");
            g.Edit(96,104,112,8,0);g.Edit(96,96,112,8,0);g.Guard.Won=true;
            g.Save(f);g=ValeGrid.Load(f);
            Check(g.Challenge(0),"legacy");
            var h=g.Arena;
            Check(Wait(h,false,12,9)==HuntEvent.Hurt&&Wait(h,false,12,9)==HuntEvent.Hurt&&Wait(h,false,12,9)==HuntEvent.Lost,"defeat");
            Check(g.BankHunt(f)==0&&h.Wins==0,"no loot");
            for(int i=0;i<4;i++)
            {
                Win(g,59);
                try{g.BankHunt(Path.Combine(f,"no","save"));throw new Exception("failure");}catch(IOException){}
                Check(g.Arena.Phase==HuntPhase.Down&&g.Arena.Wins==i,"retry");
                Check(g.BankHunt(f)==1&&g.BankHunt(f)==0,"once");
                g=ValeGrid.Load(f);
                Check(g.Arena.Streak==i+1&&g.Arena.Phase==HuntPhase.Idle,"restore");
            }
            Check(Hunt.Tier(60,0)==2&&Hunt.Tier(90,0)==3&&Hunt.Tier(75,4)==3,"tiers");
            Win(g,0);Check(g.BankHunt(f)==2&&g.Arena.Level==2,"pity");
            Check(g.Challenge(99)&&Wait(g.Arena,false,14,0)==HuntEvent.Hurt,"jump cannot dodge mark");
            g.Save(f);g=ValeGrid.Load(f);
            for(int i=0;i<6;i++){Win(g,99);g.BankHunt(f);}
            Check(g.Arena.Level==5&&g.Arena.Xp==24&&g.Challenge(0)&&g.Arena.Lives==4,"max");
            var d=SaveEnvelope.Unwrap(File.ReadAllBytes(f));d[d.Length-1]=5;
            File.WriteAllBytes(f,SaveEnvelope.Wrap(d));
            try{ValeGrid.Load(f);throw new Exception("invalid");}catch(InvalidDataException){}
            Console.WriteLine("Hunt PASS");
        }
        finally{File.Delete(f);File.Delete(f+".previous");}
    }
}
