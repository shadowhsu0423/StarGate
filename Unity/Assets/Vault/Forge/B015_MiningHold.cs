using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public sealed class MiningHold
    {
        readonly int required;
        Deposit target;
        public int Progress { get; private set; }

        public MiningHold(int requiredMs)
        {
            if (requiredMs <= 0) throw new ArgumentOutOfRangeException("requiredMs");
            required = requiredMs;
        }

        public void Cancel() { target = null; Progress = 0; }

        // Only explicit, held input contributes. Completion grants no items here.
        public bool Advance(Deposit node, bool held, int elapsedMs)
        {
            if (!held || node == null || node.Empty || elapsedMs < 0)
            {
                Cancel();
                return false;
            }
            if (target != node) { Progress = 0; target = node; }
            if (elapsedMs >= required - Progress)
            {
                Cancel();
                return true;
            }
            Progress += elapsedMs;
            return false;
        }
    }
}
