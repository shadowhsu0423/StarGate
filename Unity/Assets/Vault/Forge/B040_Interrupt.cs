using System;
using System.Collections.Generic;

namespace StarGate.Business.Depths
{
    public static class Interrupt
    {
        public static bool Try(Windup attack,long sequence,long now,int force,int resistance)
        {
            return attack!=null && force>0 && resistance>=0 && force>=resistance &&
                   attack.Stop(sequence,now);
        }
    }
}
