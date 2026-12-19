using System;

namespace StarGate.Proposals.G059
{
    public enum GuardPhase { Idle = 0, Alert = 1, Attack = 2, Stagger = 3, LostTarget = 4 }
    public enum GuardError { None = 0, InvalidConfig = 1, InvalidState = 2, InvalidInput = 3, DuplicateInput = 4 }
    public struct GuardConfig
    {
        public readonly int AlertDurationMs, AttackDurationMs, StaggerDurationMs, LostTimeoutMs, StaggerThreshold;
        public readonly double AlertRange, AttackRange;
        public GuardConfig(int alertDurationMs, int attackDurationMs, int staggerDurationMs, int lostTimeoutMs, double alertRange, double attackRange, int staggerThreshold)
        {
            AlertDurationMs = alertDurationMs; AttackDurationMs = attackDurationMs; StaggerDurationMs = staggerDurationMs;
            LostTimeoutMs = lostTimeoutMs; AlertRange = alertRange; AttackRange = attackRange; StaggerThreshold = staggerThreshold;
        }
    }
    public struct GuardInput
    {
        public readonly int DeltaMs, ImpactForce, EventSeq;
        public readonly bool HasTarget;
        public readonly double TargetDistance;
        public GuardInput(int deltaMs, bool hasTarget, double targetDistance, int impactForce, int eventSeq)
        {
            DeltaMs = deltaMs; HasTarget = hasTarget; TargetDistance = targetDistance; ImpactForce = impactForce; EventSeq = eventSeq;
        }
    }
    public struct GuardSnapshot
    {
        public readonly GuardPhase Phase;
        public readonly int ElapsedMs, AttackCount, LastEventSeq;
        public GuardSnapshot(GuardPhase phase, int elapsedMs, int attackCount, int lastEventSeq)
        {
            Phase = phase; ElapsedMs = elapsedMs; AttackCount = attackCount; LastEventSeq = lastEventSeq;
        }
    }
    public struct GuardStepResult
    {
        public readonly GuardSnapshot Next;
        public readonly GuardError Error;
        public bool Ok { get { return Error == GuardError.None; } }
        public GuardStepResult(GuardSnapshot next, GuardError error) { Next = next; Error = error; }
    }
    public static class GuardStateMachine
    {
        public static GuardSnapshot CreateInitial() { return new GuardSnapshot(GuardPhase.Idle, 0, 0, 0); }
        public static GuardStepResult Step(GuardSnapshot current, GuardConfig config, GuardInput input)
        {
            if (!IsValidConfig(config)) return new GuardStepResult(current, GuardError.InvalidConfig);
            if (!IsValidState(current)) return new GuardStepResult(current, GuardError.InvalidState);
            if (!IsValidInput(input)) return new GuardStepResult(current, GuardError.InvalidInput);
            if (input.EventSeq > 0 && input.EventSeq <= current.LastEventSeq) return new GuardStepResult(current, GuardError.DuplicateInput);
            int nextSeq = input.EventSeq > 0 ? input.EventSeq : current.LastEventSeq;
            bool inAlert = input.HasTarget && input.TargetDistance <= config.AlertRange;
            bool inAttack = input.HasTarget && input.TargetDistance <= config.AttackRange;
            GuardPhase nextPhase = current.Phase;
            int nextElapsed = current.ElapsedMs, nextAttacks = current.AttackCount;
            if (input.ImpactForce >= config.StaggerThreshold) { nextPhase = GuardPhase.Stagger; nextElapsed = 0; }
            else if (current.Phase == GuardPhase.Idle) { nextPhase = inAlert ? GuardPhase.Alert : GuardPhase.Idle; nextElapsed = 0; }
            else if (current.Phase == GuardPhase.Alert)
            {
                if (!inAlert) { nextPhase = GuardPhase.LostTarget; nextElapsed = 0; }
                else
                {
                    int elapsed = SaturatingAdd(current.ElapsedMs, input.DeltaMs);
                    if (elapsed >= config.AlertDurationMs && inAttack) { nextPhase = GuardPhase.Attack; nextElapsed = 0; nextAttacks = SaturatingAdd(current.AttackCount, 1); }
                    else nextElapsed = elapsed;
                }
            }
            else if (current.Phase == GuardPhase.Attack || current.Phase == GuardPhase.Stagger)
            {
                int limit = current.Phase == GuardPhase.Attack ? config.AttackDurationMs : config.StaggerDurationMs;
                int elapsed = SaturatingAdd(current.ElapsedMs, input.DeltaMs);
                if (elapsed >= limit) { nextPhase = inAlert ? GuardPhase.Alert : GuardPhase.LostTarget; nextElapsed = 0; }
                else nextElapsed = elapsed;
            }
            else
            {
                if (inAlert) { nextPhase = GuardPhase.Alert; nextElapsed = 0; }
                else
                {
                    int elapsed = SaturatingAdd(current.ElapsedMs, input.DeltaMs);
                    if (elapsed >= config.LostTimeoutMs) { nextPhase = GuardPhase.Idle; nextElapsed = 0; }
                    else nextElapsed = elapsed;
                }
            }
            return new GuardStepResult(new GuardSnapshot(nextPhase, nextElapsed, nextAttacks, nextSeq), GuardError.None);
        }
        private static bool IsValidConfig(GuardConfig c)
        {
            return c.AlertDurationMs > 0 && c.AttackDurationMs > 0 && c.StaggerDurationMs > 0 && c.LostTimeoutMs > 0 && c.StaggerThreshold > 0
                && IsFiniteNonNegative(c.AlertRange) && c.AlertRange > 0.0 && IsFiniteNonNegative(c.AttackRange) && c.AttackRange > 0.0 && c.AttackRange <= c.AlertRange;
        }
        private static bool IsValidState(GuardSnapshot s) { return s.ElapsedMs >= 0 && s.AttackCount >= 0 && s.LastEventSeq >= 0 && s.Phase >= GuardPhase.Idle && s.Phase <= GuardPhase.LostTarget; }
        private static bool IsValidInput(GuardInput i) { return i.DeltaMs >= 0 && i.ImpactForce >= 0 && i.EventSeq >= 0 && (!i.HasTarget || IsFiniteNonNegative(i.TargetDistance)); }
        private static bool IsFiniteNonNegative(double v) { return !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0.0; }
        private static int SaturatingAdd(int a, int b) { long s = (long)a + (long)b; return s > int.MaxValue ? int.MaxValue : (int)s; }
    }
}
