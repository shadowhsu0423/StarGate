using System;

namespace StarGate.Proposals.G061
{
    public enum BlockPhase { Idle, Active, Cooldown }
    public enum BlockOutcome { None, Parried, Blocked, BypassedAngle, BypassedNotActive, InvalidInput }

    public struct BlockConfig
    {
        public readonly long ParryWindowMs, MaxHoldMs, CooldownMs;
        public readonly double MinFacingDot, ParryDamageRatio, GuardDamageRatio;
        public BlockConfig(long parryWindowMs, long maxHoldMs, long cooldownMs, double minFacingDot, double parryDamageRatio, double guardDamageRatio)
        {
            ParryWindowMs = parryWindowMs; MaxHoldMs = maxHoldMs; CooldownMs = cooldownMs;
            MinFacingDot = minFacingDot; ParryDamageRatio = parryDamageRatio; GuardDamageRatio = guardDamageRatio;
        }
        public bool IsValid()
        {
            return ParryWindowMs > 0 && MaxHoldMs >= ParryWindowMs && CooldownMs >= 0
                && !double.IsNaN(MinFacingDot) && MinFacingDot >= -1.0 && MinFacingDot <= 1.0
                && !double.IsNaN(ParryDamageRatio) && ParryDamageRatio >= 0.0 && ParryDamageRatio <= 1.0
                && !double.IsNaN(GuardDamageRatio) && GuardDamageRatio >= 0.0 && GuardDamageRatio <= 1.0;
        }
    }

    public struct BlockState
    {
        public readonly BlockPhase Phase;
        public readonly long PhaseStartMs, LastEventMs, LastSeq;
        public BlockState(BlockPhase phase, long phaseStartMs, long lastEventMs, long lastSeq)
        {
            Phase = phase; PhaseStartMs = phaseStartMs; LastEventMs = lastEventMs; LastSeq = lastSeq;
        }
    }

    public struct BlockResult
    {
        public readonly BlockState NextState;
        public readonly BlockOutcome Outcome;
        public readonly double DamageTaken;
        public readonly string Error;
        public BlockResult(BlockState nextState, BlockOutcome outcome, double damageTaken, string error)
        {
            NextState = nextState; Outcome = outcome; DamageTaken = damageTaken; Error = error;
        }
    }

    public static class BlockWindowEvaluator
    {
        public static BlockResult BeginGuard(BlockState state, BlockConfig cfg, long nowMs, long seq)
        {
            if (!cfg.IsValid() || !IsValidState(state) || nowMs < state.LastEventMs || seq <= state.LastSeq)
                return Fail(state, "invalid_begin_input");
            BlockState s = Advance(state, cfg, nowMs);
            if (s.Phase == BlockPhase.Active || s.Phase == BlockPhase.Cooldown)
                return new BlockResult(new BlockState(s.Phase, s.PhaseStartMs, nowMs, seq), BlockOutcome.None, 0.0, null);
            return new BlockResult(new BlockState(BlockPhase.Active, nowMs, nowMs, seq), BlockOutcome.None, 0.0, null);
        }

        public static BlockResult EndGuard(BlockState state, BlockConfig cfg, long nowMs, long seq)
        {
            if (!cfg.IsValid() || !IsValidState(state) || nowMs < state.LastEventMs || seq <= state.LastSeq)
                return Fail(state, "invalid_end_input");
            BlockState s = Advance(state, cfg, nowMs);
            if (s.Phase != BlockPhase.Active)
                return new BlockResult(new BlockState(s.Phase, s.PhaseStartMs, nowMs, seq), BlockOutcome.None, 0.0, null);
            BlockPhase next = cfg.CooldownMs > 0 ? BlockPhase.Cooldown : BlockPhase.Idle;
            return new BlockResult(new BlockState(next, nowMs, nowMs, seq), BlockOutcome.None, 0.0, null);
        }

        public static BlockResult ResolveHit(BlockState state, BlockConfig cfg, long nowMs, double facingX, double facingZ, double toAttackerX, double toAttackerZ, double rawDamage)
        {
            if (!cfg.IsValid() || !IsValidState(state) || nowMs < state.LastEventMs || double.IsNaN(rawDamage) || double.IsInfinity(rawDamage) || rawDamage < 0.0)
                return Fail(state, "invalid_hit_input");
            double dot;
            if (!TryDotXZ(facingX, facingZ, toAttackerX, toAttackerZ, out dot))
                return Fail(state, "invalid_direction");
            BlockState s = Advance(state, cfg, nowMs);
            BlockState baseNext = new BlockState(s.Phase, s.PhaseStartMs, nowMs, s.LastSeq);
            if (s.Phase != BlockPhase.Active)
                return new BlockResult(baseNext, BlockOutcome.BypassedNotActive, rawDamage, null);
            if (dot < cfg.MinFacingDot)
                return new BlockResult(baseNext, BlockOutcome.BypassedAngle, rawDamage, null);
            if (nowMs - s.PhaseStartMs <= cfg.ParryWindowMs)
                return new BlockResult(new BlockState(BlockPhase.Idle, nowMs, nowMs, s.LastSeq), BlockOutcome.Parried, rawDamage * cfg.ParryDamageRatio, null);
            return new BlockResult(baseNext, BlockOutcome.Blocked, rawDamage * cfg.GuardDamageRatio, null);
        }

        private static BlockState Advance(BlockState s, BlockConfig cfg, long nowMs)
        {
            if (s.Phase == BlockPhase.Active && nowMs - s.PhaseStartMs > cfg.MaxHoldMs)
            {
                long endMs = s.PhaseStartMs + cfg.MaxHoldMs;
                if (cfg.CooldownMs == 0 || nowMs - endMs >= cfg.CooldownMs)
                    return new BlockState(BlockPhase.Idle, endMs, nowMs, s.LastSeq);
                return new BlockState(BlockPhase.Cooldown, endMs, nowMs, s.LastSeq);
            }
            if (s.Phase == BlockPhase.Cooldown && nowMs - s.PhaseStartMs >= cfg.CooldownMs)
                return new BlockState(BlockPhase.Idle, nowMs, nowMs, s.LastSeq);
            return s;
        }

        private static bool TryDotXZ(double ax, double az, double bx, double bz, out double dot)
        {
            dot = 0.0;
            double la = ax * ax + az * az, lb = bx * bx + bz * bz;
            if (double.IsNaN(la) || double.IsInfinity(la) || la <= 1e-12 || double.IsNaN(lb) || double.IsInfinity(lb) || lb <= 1e-12)
                return false;
            dot = (ax * bx + az * bz) / (Math.Sqrt(la) * Math.Sqrt(lb));
            return !double.IsNaN(dot) && !double.IsInfinity(dot);
        }

        private static bool IsValidState(BlockState s) { return s.PhaseStartMs >= 0 && s.LastEventMs >= 0 && s.PhaseStartMs <= s.LastEventMs; }
        private static BlockResult Fail(BlockState state, string err) { return new BlockResult(state, BlockOutcome.InvalidInput, 0.0, err); }
    }
}
