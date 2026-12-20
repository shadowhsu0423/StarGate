using System;
namespace StarGate.World
{
    public enum AimKind { Air, Solid, Enemy }
    public enum HandAction { Idle, Swing, Tap, Attack, Windup, Dig, Locked }
    // One press owns one action family, even if the camera or target moves.
    public sealed class StrikeInput
    {
        public const float Hold=.16f;
        bool blocked,held,controller;
        AimKind first;
        float elapsed;
        public void Interrupt(){blocked=true;held=false;elapsed=0;}
        public HandAction Step(bool mouse,bool trigger,bool placing,AimKind aim,float dt)
        {
            if(!mouse&&!trigger)
            {
                held=blocked=false;elapsed=0;
                return HandAction.Idle;
            }
            if(blocked||placing||mouse==trigger||(held&&controller!=trigger))
            {
                Interrupt();return HandAction.Locked;
            }
            if(!held)
            {
                first=aim;held=true;controller=trigger;
                return first==AimKind.Solid?HandAction.Tap:first==AimKind.Enemy?HandAction.Attack:HandAction.Swing;
            }
            if(first!=AimKind.Solid||aim!=AimKind.Solid)
            {
                Interrupt();return HandAction.Locked;
            }
            if(dt>0)elapsed+=Math.Min(dt,.08f);
            return elapsed+.00001f>=Hold?HandAction.Dig:HandAction.Windup;
        }
    }
}
