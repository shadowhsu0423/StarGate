using System;
using System.Collections.Generic;

namespace StarGate.Business.Depths
{
    public sealed class Windup
    {
        public long Sequence { get; private set; }
        public long Due { get; private set; }
        public bool Pending { get; private set; }
        long last;
        public bool Start(long sequence,long now,int delay)
        {
            if (Pending || sequence<=Sequence || now<last || delay<=0 || now>long.MaxValue-delay) return false;
            Sequence=sequence; last=now; Due=now+delay; Pending=true;
            return true;
        }
        public bool Resolve(long sequence,long now)
        {
            if (!Pending || sequence!=Sequence || now<last) return false;
            last=now;
            if (now<Due) return false;
            Pending=false;
            return true;
        }
        internal bool Stop(long sequence,long now)
        {
            if (!Pending || sequence!=Sequence || now<last || now>=Due) return false;
            last=now; Pending=false;
            return true;
        }
    }
}
