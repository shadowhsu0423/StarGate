namespace StarGate.Proposals.G060
{
    public enum DodgeStatus { Ok, InvalidConfig, InvalidState, InvalidInput, AlreadyActive, OnCooldown, InsufficientStamina, DuplicateInput }
    public enum HitOutcome { None, Landed, Evaded, IgnoredDuplicate, Invalid }

    public struct DodgeConfig
    {
        public readonly int MaxStamina, StaminaCost, InvulnMs, ActiveMs, CooldownMs;
        public readonly bool DodgeBeforeHit;
        public DodgeConfig(int maxStamina, int staminaCost, int invulnMs, int activeMs, int cooldownMs, bool dodgeBeforeHit)
        {
            MaxStamina = maxStamina; StaminaCost = staminaCost; InvulnMs = invulnMs;
            ActiveMs = activeMs; CooldownMs = cooldownMs; DodgeBeforeHit = dodgeBeforeHit;
        }
        public bool IsValid()
        {
            return MaxStamina > 0 && StaminaCost > 0 && StaminaCost <= MaxStamina
                && InvulnMs >= 0 && ActiveMs > 0 && InvulnMs <= ActiveMs && CooldownMs >= 0;
        }
    }

    public struct DodgeState
    {
        public readonly int Stamina, InvulnRemainingMs, ActiveRemainingMs, CooldownRemainingMs, LastInputId, LastHitId;
        public DodgeState(int stamina, int invulnRemainingMs, int activeRemainingMs, int cooldownRemainingMs, int lastInputId, int lastHitId)
        {
            Stamina = stamina; InvulnRemainingMs = invulnRemainingMs; ActiveRemainingMs = activeRemainingMs;
            CooldownRemainingMs = cooldownRemainingMs; LastInputId = lastInputId; LastHitId = lastHitId;
        }
        public bool IsActive { get { return ActiveRemainingMs > 0; } }
        public bool IsInvulnerable { get { return InvulnRemainingMs > 0; } }
        public bool IsOnCooldown { get { return ActiveRemainingMs == 0 && CooldownRemainingMs > 0; } }
    }

    public static class DodgeWindow
    {
        public static bool TryCreateState(DodgeConfig config, out DodgeState state)
        {
            if (!config.IsValid()) { state = new DodgeState(); return false; }
            state = new DodgeState(config.MaxStamina, 0, 0, 0, 0, 0);
            return true;
        }

        public static DodgeStatus TryStartDodge(DodgeState state, DodgeConfig config, int inputId, out DodgeState nextState)
        {
            nextState = state;
            if (!config.IsValid()) return DodgeStatus.InvalidConfig;
            if (!IsStateValid(state, config)) return DodgeStatus.InvalidState;
            if (inputId <= 0) return DodgeStatus.InvalidInput;
            if (inputId == state.LastInputId) return DodgeStatus.DuplicateInput;
            if (state.ActiveRemainingMs > 0) return DodgeStatus.AlreadyActive;
            if (state.CooldownRemainingMs > 0) return DodgeStatus.OnCooldown;
            if (state.Stamina < config.StaminaCost) return DodgeStatus.InsufficientStamina;
            nextState = new DodgeState(state.Stamina - config.StaminaCost, config.InvulnMs, config.ActiveMs, config.CooldownMs, inputId, state.LastHitId);
            return DodgeStatus.Ok;
        }

        public static DodgeStatus TryAdvance(DodgeState state, DodgeConfig config, int deltaMs, int staminaRegen, out DodgeState nextState)
        {
            nextState = state;
            if (!config.IsValid()) return DodgeStatus.InvalidConfig;
            if (!IsStateValid(state, config)) return DodgeStatus.InvalidState;
            if (deltaMs < 0 || staminaRegen < 0) return DodgeStatus.InvalidInput;
            int invuln = deltaMs >= state.InvulnRemainingMs ? 0 : state.InvulnRemainingMs - deltaMs;
            int active = deltaMs >= state.ActiveRemainingMs ? 0 : state.ActiveRemainingMs - deltaMs;
            int rem = deltaMs > state.ActiveRemainingMs ? deltaMs - state.ActiveRemainingMs : 0;
            int cooldown = rem >= state.CooldownRemainingMs ? 0 : state.CooldownRemainingMs - rem;
            long sum = (long)state.Stamina + (long)staminaRegen;
            int stamina = sum > config.MaxStamina ? config.MaxStamina : (int)sum;
            nextState = new DodgeState(stamina, invuln, active, cooldown, state.LastInputId, state.LastHitId);
            return DodgeStatus.Ok;
        }

        public static DodgeStatus ResolveStep(DodgeState state, DodgeConfig config, bool requestDodge, int inputId, bool incomingHit, int hitId, out DodgeState nextState, out DodgeStatus dodgeStatus, out HitOutcome hitOutcome)
        {
            nextState = state;
            dodgeStatus = DodgeStatus.Ok;
            hitOutcome = HitOutcome.None;
            if (!config.IsValid()) { dodgeStatus = DodgeStatus.InvalidConfig; hitOutcome = HitOutcome.Invalid; return DodgeStatus.InvalidConfig; }
            if (!IsStateValid(state, config)) { dodgeStatus = DodgeStatus.InvalidState; hitOutcome = HitOutcome.Invalid; return DodgeStatus.InvalidState; }
            if ((requestDodge && inputId <= 0) || (incomingHit && hitId <= 0)) { dodgeStatus = DodgeStatus.InvalidInput; hitOutcome = HitOutcome.Invalid; return DodgeStatus.InvalidInput; }
            DodgeState work = state;
            if (config.DodgeBeforeHit)
            {
                if (requestDodge) dodgeStatus = TryStartDodge(work, config, inputId, out work);
                if (incomingHit) hitOutcome = ApplyHit(work, hitId, out work);
            }
            else
            {
                if (incomingHit) hitOutcome = ApplyHit(work, hitId, out work);
                if (requestDodge) dodgeStatus = TryStartDodge(work, config, inputId, out work);
            }
            nextState = work;
            return DodgeStatus.Ok;
        }

        private static HitOutcome ApplyHit(DodgeState state, int hitId, out DodgeState nextState)
        {
            if (hitId == state.LastHitId) { nextState = state; return HitOutcome.IgnoredDuplicate; }
            nextState = new DodgeState(state.Stamina, state.InvulnRemainingMs, state.ActiveRemainingMs, state.CooldownRemainingMs, state.LastInputId, hitId);
            return state.IsInvulnerable ? HitOutcome.Evaded : HitOutcome.Landed;
        }

        private static bool IsStateValid(DodgeState s, DodgeConfig c)
        {
            return s.Stamina >= 0 && s.Stamina <= c.MaxStamina && s.InvulnRemainingMs >= 0
                && s.ActiveRemainingMs >= 0 && s.InvulnRemainingMs <= s.ActiveRemainingMs
                && s.ActiveRemainingMs <= c.ActiveMs && s.CooldownRemainingMs >= 0 && s.CooldownRemainingMs <= c.CooldownMs
                && s.LastInputId >= 0 && s.LastHitId >= 0;
        }
    }
}
