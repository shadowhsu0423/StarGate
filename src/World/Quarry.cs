using System;
using StarGate.Proposals.G059;
namespace StarGate.World
{
    public sealed partial class ValeGrid
    {
        public readonly Quarry Guard=new Quarry();
    }

    public enum Pulse { None, Aim, Dodge, Cover, Hit, Repelled, Strike, Won, Severed, Reflected }
    public sealed class Quarry
    {
        public const int Windup=1350,Open=1700;
        static readonly GuardConfig Config=new GuardConfig(Windup,Open,600,2500,8,8,1);
        public const int ReflectedOpen=3100;
        static readonly GuardConfig Extended=new GuardConfig(Windup,ReflectedOpen,600,2500,8,8,1);
        public bool Reflected {get;private set;}
        GuardSnapshot state;
        public bool Won {get;internal set;}
        public bool Warning {get{return !Won&&state.Phase==GuardPhase.Alert;}}
        public bool Vulnerable {get{return !Won&&state.Phase==GuardPhase.Attack;}}
        public int Elapsed {get{return state.ElapsedMs;}}
        public int Armour {get;private set;}
        public int Resolve {get;private set;}
        public int Charge {get;private set;}
        public bool Active {get{return !Won&&state.Phase!=GuardPhase.Idle&&state.Phase!=GuardPhase.LostTarget;}}
        int shockMs;
        double shockX,shockY,shockZ;
        public Quarry(){Reset();}
        public void Reset()
        {
            state=GuardStateMachine.CreateInitial();
            Armour=Resolve=3;
            shockMs=0;Reflected=false;
        }
        public Pulse Tick(int ms,double range,bool exposed,bool inside,double targetX,double targetY,double targetZ,TracePath trace=TracePath.Outside)
        {
            if(Won||ms<=0)return Pulse.None;
            ms=Math.Min(ms,100);
            shockMs=Math.Max(0,shockMs-ms);
            var prior=state.Phase;
            // Once aimed, the strike lands on the recorded spot even if the player steps aside.
            var result=GuardStateMachine.Step(state,Reflected?Extended:Config,new GuardInput(ms,Warning||exposed,Warning?0:range,0,0));
            if(!result.Ok)throw new InvalidOperationException("Guard state");
            state=result.Next;
            if(prior==state.Phase)return Pulse.None;
            Reflected=false;
            if(Warning)return Pulse.Aim;
            if(state.Phase==GuardPhase.Idle){Armour=Resolve=3;}
            if(!Vulnerable)return Pulse.None;
            if(!exposed)return Pulse.Cover;
            if(trace==TracePath.Cut)return Pulse.Severed;
            if(trace==TracePath.Return){Reflected=true;return Pulse.Reflected;}
            shockX=targetX;shockY=targetY;shockZ=targetZ;shockMs=6500;
            if(!inside)return Pulse.Dodge;
            if(--Resolve>0)
            {
                state=GuardStateMachine.Step(state,Config,new GuardInput(0,true,0,1,0)).Next;
                return Pulse.Hit;
            }
            Reset();return Pulse.Repelled;
        }
        public Pulse Counter()
        {
            if(!Vulnerable)return Pulse.None;
            Reflected=false;
            if(--Armour==0){Won=true;shockMs=0;return Pulse.Won;}
            state=GuardStateMachine.Step(state,Config,new GuardInput(0,true,0,1,0)).Next;
            return Pulse.Strike;
        }
        public float MiningFactor(int x,int y,int z,byte block,bool pick)
        {
            if(block!=2&&block!=4)return 1;
            if(Won&&pick&&Charge==2)return 2;
            double dx=x+.5-shockX,dz=z+.5-shockZ;
            return shockMs>0&&dx*dx+dz*dz<=4&&Math.Abs(y+.5-shockY)<=3?2:1;
        }
        public void Mined(byte block,bool pick)
        {
            if(Won&&pick&&(block==2||block==4))Charge=(Charge+1)%3;
        }
    }
}
