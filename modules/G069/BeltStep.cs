using System;

namespace StarGate.Proposals.G069
{
    public enum StepStatus { Ok = 0, Duplicate = 1, InvalidInput = 2, Overflow = 3 }

    public sealed class BeltConfig
    {
        public readonly int MaxNodes;
        public BeltConfig(int maxNodes) { MaxNodes = maxNodes; }
    }

    public sealed class BeltState
    {
        public readonly int[] Next, AltNext;
        public readonly string[] Items;
        public readonly byte[] Toggle;
        public readonly long StepCount, LastTickId;
        public readonly bool HasTick;
        public BeltState(int[] next, int[] altNext, string[] items, byte[] toggle, long stepCount, long lastTickId, bool hasTick)
        {
            Next = next; AltNext = altNext; Items = items; Toggle = toggle;
            StepCount = stepCount; LastTickId = lastTickId; HasTick = hasTick;
        }
        public BeltState Clone()
        {
            return new BeltState(Next == null ? null : (int[])Next.Clone(), AltNext == null ? null : (int[])AltNext.Clone(),
                Items == null ? null : (string[])Items.Clone(), Toggle == null ? null : (byte[])Toggle.Clone(), StepCount, LastTickId, HasTick);
        }
    }

    public sealed class StepResult
    {
        public readonly StepStatus Status;
        public readonly BeltState State;
        public readonly int MovedCount, BlockedCount;
        public readonly string Error;
        public StepResult(StepStatus status, BeltState state, int movedCount, int blockedCount, string error)
        {
            Status = status; State = state; MovedCount = movedCount; BlockedCount = blockedCount; Error = error;
        }
    }

    public static class BeltStepper
    {
        public static StepResult Step(BeltState state, BeltConfig config, long tickId)
        {
            string err = Validate(state, config, tickId);
            if (err != null) return new StepResult(StepStatus.InvalidInput, state == null ? null : state.Clone(), 0, 0, err);
            if (state.HasTick && tickId == state.LastTickId) return new StepResult(StepStatus.Duplicate, state.Clone(), 0, 0, null);
            if (state.StepCount == long.MaxValue) return new StepResult(StepStatus.Overflow, state.Clone(), 0, 0, "step.overflow");
            int n = state.Next.Length;
            int[] moveTo = new int[n], claimedBy = new int[n];
            for (int i = 0; i < n; i++) { moveTo[i] = -1; claimedBy[i] = -1; }
            byte[] nextToggle = (byte[])state.Toggle.Clone();
            bool progress = true;
            while (progress)
            {
                progress = false;
                while (ResolvePass(state, moveTo, claimedBy, nextToggle, false)) progress = true;
                if (ResolvePass(state, moveTo, claimedBy, nextToggle, true)) progress = true;
            }
            string[] nextItems = new string[n];
            int moved = 0, blocked = 0;
            for (int i = 0; i < n; i++)
            {
                if (state.Items[i] == null) continue;
                if (moveTo[i] >= 0) { nextItems[moveTo[i]] = state.Items[i]; moved++; }
                else { nextItems[i] = state.Items[i]; blocked++; }
            }
            BeltState next = new BeltState((int[])state.Next.Clone(), (int[])state.AltNext.Clone(), nextItems, nextToggle, state.StepCount + 1, tickId, true);
            return new StepResult(StepStatus.Ok, next, moved, blocked, null);
        }

        private static bool ResolvePass(BeltState s, int[] moveTo, int[] claimedBy, byte[] nextToggle, bool useFallback)
        {
            int n = s.Next.Length;
            bool changed = false;
            for (int t = 0; t < n; t++)
            {
                if (claimedBy[t] >= 0 || (s.Items[t] != null && moveTo[t] < 0)) continue;
                int winner = -1, contenders = 0;
                bool rev = s.Toggle[t] == 1;
                for (int k = 0; k < n; k++)
                {
                    int src = rev ? (n - 1 - k) : k;
                    if (s.Items[src] == null || moveTo[src] >= 0) continue;
                    int p1 = (s.AltNext[src] >= 0 && s.Toggle[src] == 1) ? s.AltNext[src] : s.Next[src];
                    int p2 = (s.AltNext[src] >= 0 && s.Toggle[src] == 1) ? s.Next[src] : s.AltNext[src];
                    if ((!useFallback && p1 == t) || (useFallback && p2 == t)) { if (winner < 0) winner = src; contenders++; }
                }
                if (winner >= 0)
                {
                    moveTo[winner] = t; claimedBy[t] = winner;
                    if (contenders > 1) nextToggle[t] = (byte)(1 - s.Toggle[t]);
                    if (s.AltNext[winner] >= 0) nextToggle[winner] = (byte)(1 - s.Toggle[winner]);
                    changed = true;
                }
            }
            return changed;
        }

        private static string Validate(BeltState s, BeltConfig cfg, long tickId)
        {
            if (cfg == null || cfg.MaxNodes <= 0) return "cfg.invalid";
            if (s == null || s.Next == null || s.AltNext == null || s.Items == null || s.Toggle == null) return "state.null";
            int n = s.Next.Length;
            if (n <= 0 || n > cfg.MaxNodes || s.AltNext.Length != n || s.Items.Length != n || s.Toggle.Length != n) return "state.length";
            if (s.StepCount < 0 || tickId <= 0 || (s.HasTick && tickId < s.LastTickId)) return "tick.invalid";
            for (int i = 0; i < n; i++)
            {
                if (s.Next[i] < -1 || s.Next[i] >= n || s.Next[i] == i) return "edge.next";
                if (s.AltNext[i] < -1 || s.AltNext[i] >= n || s.AltNext[i] == i) return "edge.alt";
                if (s.AltNext[i] >= 0 && (s.Next[i] < 0 || s.AltNext[i] == s.Next[i])) return "edge.dup";
                if (s.Toggle[i] > 1) return "toggle.invalid";
                if (s.Items[i] != null && s.Items[i].Trim().Length == 0) return "item.empty";
            }
            return null;
        }
    }
}
