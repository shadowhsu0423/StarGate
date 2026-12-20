using System;
using StarGate.World;
class StrikeInputTests
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main()
    {
        foreach(int fps in new[]{30,60,120})
        foreach(bool pad in new[]{false,true})
        {
            var gate=new StrikeInput();
            float dt=1f/fps;
            Func<AimKind,HandAction> press=t=>gate.Step(!pad,pad,false,t,dt);
            Action release=()=>gate.Step(false,false,false,AimKind.Air,0);
            Check(press(AimKind.Air)==HandAction.Swing,"air");
            for(int i=0;i<fps;i++)Check(press(AimKind.Solid)==HandAction.Locked,"miss to terrain");
            release();
            Check(press(AimKind.Enemy)==HandAction.Attack&&press(AimKind.Enemy)==HandAction.Locked,"one strike");
            Check(press(AimKind.Solid)==HandAction.Locked,"enemy to wall");
            release();
            Check(press(AimKind.Solid)==HandAction.Tap,"tap");
            int n=1;
            while(n<fps&&press(AimKind.Solid)==HandAction.Windup)n++;
            Check(n*dt>=.15999f&&n*dt<.1601f+dt,"threshold");
            Check(press(AimKind.Solid)==HandAction.Dig,"hold");
            Check(press(AimKind.Enemy)==HandAction.Locked&&press(AimKind.Solid)==HandAction.Locked,"interruption");
            release();press(AimKind.Solid);
            Check(gate.Step(pad,!pad,false,AimKind.Solid,dt)==HandAction.Locked,"device");
            release();press(AimKind.Solid);gate.Interrupt();
            Check(press(AimKind.Solid)==HandAction.Locked,"focus");
            release();Check(gate.Step(!pad,pad,true,AimKind.Solid,dt)==HandAction.Locked,"place conflict");
            release();Check(gate.Step(true,true,false,AimKind.Enemy,dt)==HandAction.Locked,"two inputs");
            release();press(AimKind.Solid);
            Check(gate.Step(!pad,pad,false,AimKind.Solid,5)==HandAction.Windup,"stall");
        }
        var h=new Hunt();
        Check(h.Begin(0),"begin");
        int before=h.Left;
        Check(h.QuickStrike()==HuntEvent.Strike&&h.Hp==2&&h.Left==before,"quick");
        Check(h.Braced&&h.QuickStrike()==HuntEvent.None&&h.Hp==2,"no spam");
        for(int i=0;i<15;i++)h.Tick(100,true,12,0);
        Check(h.Strike()==HuntEvent.Strike&&h.QuickStrike()==HuntEvent.Break,"counter and finish");
        Check(h.QuickStrike()==HuntEvent.None,"no duplicate");
        Console.WriteLine("StrikeInput PASS");
    }
}
