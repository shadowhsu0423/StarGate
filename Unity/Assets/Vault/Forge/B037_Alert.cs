using System;
using System.Collections.Generic;

namespace StarGate.Business.Depths
{
    public sealed class Alert
    {
        readonly int enter,exit;
        public bool Active { get; private set; }
        public Alert(int enterDistance,int exitDistance)
        {
            if (enterDistance<0 || exitDistance<enterDistance) throw new ArgumentException("radii");
            enter=enterDistance; exit=exitDistance;
        }
        public bool Observe(int distance,bool visible)
        {
            Active=visible && distance>=0 && distance<=(Active ? exit : enter);
            return Active;
        }
    }
}
