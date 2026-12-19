using System;

namespace StarGate.Proposals.G025
{
    public enum JumpError { None = 0, InvalidConfig = 1, InvalidState = 2, InvalidDelta = 3 }

    public struct JumpConfig
    {
        public readonly float CoyoteSeconds;
        public readonly float BufferSeconds;
        public readonly float MinJumpIntervalSeconds;
        public JumpConfig(float coyoteSeconds, float bufferSeconds, float minJumpIntervalSeconds)
        {
            CoyoteSeconds = coyoteSeconds;
            BufferSeconds = bufferSeconds;
            MinJumpIntervalSeconds = minJumpIntervalSeconds;
        }
    }

    public struct JumpInput
    {
        public readonly bool IsGrounded;
        public readonly bool JumpHeld;
        public readonly float DeltaSeconds;
        public JumpInput(bool isGrounded, bool jumpHeld, float deltaSeconds)
        {
            IsGrounded = isGrounded;
            JumpHeld = jumpHeld;
            DeltaSeconds = deltaSeconds;
        }
    }

    public struct JumpState
    {
        public readonly float CoyoteRemaining;
        public readonly float BufferRemaining;
        public readonly float CooldownRemaining;
        public readonly bool WasJumpHeld;
        public JumpState(float coyoteRemaining, float bufferRemaining, float cooldownRemaining, bool wasJumpHeld)
        {
            CoyoteRemaining = coyoteRemaining;
            BufferRemaining = bufferRemaining;
            CooldownRemaining = cooldownRemaining;
            WasJumpHeld = wasJumpHeld;
        }
    }

    public struct JumpStepResult
    {
        public readonly JumpState NextState;
        public readonly bool JumpTriggered;
        public readonly JumpError Error;
        public JumpStepResult(JumpState nextState, bool jumpTriggered, JumpError error)
        {
            NextState = nextState;
            JumpTriggered = jumpTriggered;
            Error = error;
        }
    }

    public static class JumpWindow
    {
        public static JumpState CreateInitialState() { return new JumpState(0f, 0f, 0f, false); }

        public static bool TryStep(JumpState state, JumpConfig config, JumpInput input, out JumpStepResult result)
        {
            if (!IsValid(config.CoyoteSeconds) || !IsValid(config.BufferSeconds) || !IsValid(config.MinJumpIntervalSeconds))
                return Fail(state, JumpError.InvalidConfig, out result);
            if (!IsValid(state.CoyoteRemaining) || !IsValid(state.BufferRemaining) || !IsValid(state.CooldownRemaining))
                return Fail(state, JumpError.InvalidState, out result);
            if (!IsValid(input.DeltaSeconds))
                return Fail(state, JumpError.InvalidDelta, out result);

            float dt = input.DeltaSeconds;
            float cooldown = SubClampZero(state.CooldownRemaining, dt);
            float coyote = input.IsGrounded ? (cooldown <= 0f ? config.CoyoteSeconds : 0f) : SubClampZero(state.CoyoteRemaining, dt);
            bool risingEdge = input.JumpHeld && !state.WasJumpHeld;
            float buffer = risingEdge ? config.BufferSeconds : SubClampZero(state.BufferRemaining, dt);
            bool triggered = (risingEdge || buffer > 0f) && (input.IsGrounded || coyote > 0f) && cooldown <= 0f;
            if (triggered)
            {
                coyote = 0f;
                buffer = 0f;
                cooldown = config.MinJumpIntervalSeconds;
            }

            result = new JumpStepResult(new JumpState(coyote, buffer, cooldown, input.JumpHeld), triggered, JumpError.None);
            return true;
        }

        private static bool Fail(JumpState state, JumpError err, out JumpStepResult result)
        {
            result = new JumpStepResult(state, false, err);
            return false;
        }

        private static bool IsValid(float value) { return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f; }
        private static float SubClampZero(float value, float delta) { return value > delta ? value - delta : 0f; }
    }
}
