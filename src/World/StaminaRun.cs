using System;

namespace StarGate.Proposals.G048
{
    public enum StaminaStatus { Ok = 0, InvalidConfig = 1, InvalidDelta = 2, InvalidState = 3 }

    public struct StaminaConfig
    {
        public readonly float MaxStamina;
        public readonly float DrainPerSecond;
        public readonly float RegenPerSecond;
        public readonly float RecoveryThreshold;
        public readonly float RegenDelaySeconds;

        public StaminaConfig(float maxStamina, float drainPerSecond, float regenPerSecond, float recoveryThreshold, float regenDelaySeconds)
        {
            MaxStamina = maxStamina;
            DrainPerSecond = drainPerSecond;
            RegenPerSecond = regenPerSecond;
            RecoveryThreshold = recoveryThreshold;
            RegenDelaySeconds = regenDelaySeconds;
        }

        public bool IsValid()
        {
            return IsFinite(MaxStamina) && MaxStamina > 0f
                && IsFinite(DrainPerSecond) && DrainPerSecond > 0f
                && IsFinite(RegenPerSecond) && RegenPerSecond > 0f
                && IsFinite(RecoveryThreshold) && RecoveryThreshold > 0f && RecoveryThreshold <= MaxStamina
                && IsFinite(RegenDelaySeconds) && RegenDelaySeconds >= 0f;
        }

        internal static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }

    public struct StaminaState
    {
        public readonly float Current;
        public readonly bool IsExhausted;
        public readonly bool IsSprinting;
        public readonly float RegenDelayRemaining;

        public StaminaState(float current, bool isExhausted, bool isSprinting, float regenDelayRemaining)
        {
            Current = current;
            IsExhausted = isExhausted;
            IsSprinting = isSprinting;
            RegenDelayRemaining = regenDelayRemaining;
        }
    }

    public struct StepResult
    {
        public readonly StaminaStatus Status;
        public readonly StaminaState State;
        public readonly bool ExhaustedEntered;
        public readonly bool ExhaustedCleared;

        public StepResult(StaminaStatus status, StaminaState state, bool exhaustedEntered, bool exhaustedCleared)
        {
            Status = status;
            State = state;
            ExhaustedEntered = exhaustedEntered;
            ExhaustedCleared = exhaustedCleared;
        }
    }

    public static class StaminaRun
    {
        public static bool TryCreateInitial(StaminaConfig config, out StaminaState state)
        {
            if (!config.IsValid()) { state = default(StaminaState); return false; }
            state = new StaminaState(config.MaxStamina, false, false, 0f);
            return true;
        }

        public static StepResult Step(StaminaState state, StaminaConfig config, bool sprintRequested, bool isMoving, float deltaSeconds)
        {
            if (!config.IsValid()) return new StepResult(StaminaStatus.InvalidConfig, state, false, false);
            if (!StaminaConfig.IsFinite(deltaSeconds) || deltaSeconds < 0f) return new StepResult(StaminaStatus.InvalidDelta, state, false, false);
            if (!StaminaConfig.IsFinite(state.Current) || state.Current < 0f || state.Current > config.MaxStamina
                || !StaminaConfig.IsFinite(state.RegenDelayRemaining) || state.RegenDelayRemaining < 0f)
            {
                return new StepResult(StaminaStatus.InvalidState, state, false, false);
            }
            bool canSprint = !state.IsExhausted && sprintRequested && isMoving && state.Current > 0f;
            if (deltaSeconds == 0f)
            {
                bool clearedNow = state.IsExhausted && state.Current >= config.RecoveryThreshold;
                StaminaState same = new StaminaState(state.Current, state.IsExhausted && !clearedNow, canSprint, state.RegenDelayRemaining);
                return new StepResult(StaminaStatus.Ok, same, false, clearedNow);
            }
            if (canSprint)
            {
                double next = (double)state.Current - (double)config.DrainPerSecond * (double)deltaSeconds;
                if (next <= 0.0)
                {
                    return new StepResult(StaminaStatus.Ok, new StaminaState(0f, true, false, config.RegenDelaySeconds), true, false);
                }
                return new StepResult(StaminaStatus.Ok, new StaminaState((float)next, false, true, config.RegenDelaySeconds), false, false);
            }
            double delayLeft = (double)state.RegenDelayRemaining - (double)deltaSeconds;
            double regenTime = delayLeft < 0.0 ? -delayLeft : 0.0;
            if (delayLeft < 0.0) delayLeft = 0.0;
            double recovered = (double)state.Current + (double)config.RegenPerSecond * regenTime;
            if (recovered > (double)config.MaxStamina) recovered = (double)config.MaxStamina;
            float nextCurrent = (float)recovered;
            bool cleared = state.IsExhausted && nextCurrent >= config.RecoveryThreshold;
            StaminaState idle = new StaminaState(nextCurrent, state.IsExhausted && !cleared, false, (float)delayLeft);
            return new StepResult(StaminaStatus.Ok, idle, false, cleared);
        }
    }
}
