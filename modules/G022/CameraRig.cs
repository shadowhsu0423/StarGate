using System;

namespace StarGate.Proposals.G022
{
    public enum CameraViewMode { FirstPerson = 0, ThirdPerson = 1, TopDown = 2 }

    public struct CameraRigConfig
    {
        public float MinDistance;
        public float MaxDistance;
        public float CollisionPadding;
        public float PullInSpeed;
        public float RecoverSpeed;
        public float RecoverDelay;
    }

    public struct CameraRigInput
    {
        public CameraViewMode Mode;
        public float DesiredDistance;
        public bool HasOcclusion;
        public float HitDistance;
        public float DeltaTime;
    }

    public struct CameraRigState
    {
        public float CurrentDistance;
        public float RecoverTimer;
        public bool IsOccluded;
    }

    public static class CameraRig
    {
        public static bool TryCreateState(float initialDistance, CameraRigConfig config, out CameraRigState state, out string error)
        {
            state = default(CameraRigState);
            if (!TryValidateConfig(config, out error)) return false;
            if (!IsFiniteNonNegative(initialDistance)) { error = "invalid_initial_distance"; return false; }
            state.CurrentDistance = Clamp(initialDistance, config.MinDistance, config.MaxDistance);
            error = null;
            return true;
        }

        public static bool TryStep(CameraRigState current, CameraRigInput input, CameraRigConfig config, out CameraRigState next, out string error)
        {
            next = current;
            if (!TryValidateConfig(config, out error)) return false;
            if (!IsFiniteNonNegative(current.CurrentDistance) || !IsFiniteNonNegative(current.RecoverTimer))
            { error = "invalid_state"; return false; }
            if (!Enum.IsDefined(typeof(CameraViewMode), input.Mode)) { error = "invalid_mode"; return false; }
            if (!IsFiniteNonNegative(input.DesiredDistance) || !IsFiniteNonNegative(input.DeltaTime))
            { error = "invalid_input"; return false; }
            if (input.HasOcclusion && !IsFiniteNonNegative(input.HitDistance))
            { error = "invalid_hit_distance"; return false; }
            float desired = input.Mode == CameraViewMode.FirstPerson
                ? config.MinDistance
                : Clamp(input.DesiredDistance, config.MinDistance, config.MaxDistance);
            float target = desired;
            bool occluded = false;
            if (input.HasOcclusion && input.Mode != CameraViewMode.FirstPerson)
            {
                float safeHit = input.HitDistance > config.CollisionPadding ? input.HitDistance - config.CollisionPadding : 0f;
                float clampedHit = Clamp(safeHit, config.MinDistance, config.MaxDistance);
                if (clampedHit < desired) { target = clampedHit; occluded = true; }
            }
            float nextDist = Clamp(current.CurrentDistance, config.MinDistance, config.MaxDistance);
            float nextTimer = Clamp(current.RecoverTimer, 0f, config.RecoverDelay);
            if (target < nextDist)
            {
                nextTimer = 0f;
                nextDist = (config.PullInSpeed == 0f) ? target : MoveToward(nextDist, target, config.PullInSpeed, input.DeltaTime);
            }
            else if (target > nextDist)
            {
                float waitLeft = config.RecoverDelay - nextTimer;
                float moveDt = 0f;
                if (input.DeltaTime >= waitLeft) { nextTimer = config.RecoverDelay; moveDt = input.DeltaTime - waitLeft; }
                else { nextTimer += input.DeltaTime; }
                if (moveDt > 0f) nextDist = MoveToward(nextDist, target, config.RecoverSpeed, moveDt);
            }
            else if (occluded) { nextTimer = 0f; }
            next.CurrentDistance = Clamp(nextDist, config.MinDistance, config.MaxDistance);
            next.RecoverTimer = nextTimer;
            next.IsOccluded = occluded;
            error = null;
            return true;
        }

        private static bool TryValidateConfig(CameraRigConfig c, out string error)
        {
            if (!IsFiniteNonNegative(c.MinDistance) || !IsFiniteNonNegative(c.MaxDistance) || c.MinDistance > c.MaxDistance)
            { error = "invalid_distance_range"; return false; }
            if (!IsFiniteNonNegative(c.CollisionPadding) || !IsFiniteNonNegative(c.PullInSpeed) || !IsFiniteNonNegative(c.RecoverDelay))
            { error = "invalid_config_param"; return false; }
            if (!IsFiniteNonNegative(c.RecoverSpeed) || c.RecoverSpeed <= 0f)
            { error = "invalid_recover_speed"; return false; }
            error = null;
            return true;
        }

        private static float MoveToward(float from, float to, float speed, float dt)
        {
            if (dt <= 0f || from == to) return from;
            float diff = Math.Abs(to - from);
            float step = speed * dt;
            if (float.IsInfinity(step) || float.IsNaN(step) || step >= diff) return to;
            return from < to ? from + step : from - step;
        }

        private static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
        private static bool IsFiniteNonNegative(float v) { return !float.IsNaN(v) && !float.IsInfinity(v) && v >= 0f; }
    }
}
