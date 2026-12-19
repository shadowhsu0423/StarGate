using System;
namespace StarGate.Proposals.G024
{
    public enum MotionMode { Idle, Walking, Sliding }
    public enum MotionError { None, InvalidConfig, InvalidState, InvalidInput, InvalidNormal, NumericOverflow }
    public struct Vec3
    {
        public readonly double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double LengthSquared() { return X * X + Y * Y + Z * Z; }
        public double Length() { return Math.Sqrt(LengthSquared()); }
        public bool IsFinite() { return !double.IsNaN(X) && !double.IsInfinity(X) && !double.IsNaN(Y) && !double.IsInfinity(Y) && !double.IsNaN(Z) && !double.IsInfinity(Z); }
    }
    public struct MotionConfig
    {
        public readonly double MaxSpeed, Acceleration, Deceleration, MaxSlopeDegrees, UphillScale, SlideSpeed, DeadZone, MaxDeltaTime, PositionLimit;
        public MotionConfig(double maxSpeed, double acceleration, double deceleration, double maxSlopeDegrees, double uphillScale, double slideSpeed, double deadZone, double maxDeltaTime, double positionLimit)
        {
            MaxSpeed = maxSpeed; Acceleration = acceleration; Deceleration = deceleration; MaxSlopeDegrees = maxSlopeDegrees;
            UphillScale = uphillScale; SlideSpeed = slideSpeed; DeadZone = deadZone; MaxDeltaTime = maxDeltaTime; PositionLimit = positionLimit;
        }
        public static MotionConfig Default() { return new MotionConfig(6.0, 24.0, 30.0, 45.0, 0.85, 4.0, 0.05, 0.25, 1e7); }
    }
    public struct MotionInput
    {
        public readonly double MoveX, MoveZ, DeltaTime;
        public readonly Vec3 GroundNormal;
        public MotionInput(double moveX, double moveZ, double deltaTime, Vec3 groundNormal) { MoveX = moveX; MoveZ = moveZ; DeltaTime = deltaTime; GroundNormal = groundNormal; }
    }
    public struct MotionState
    {
        public readonly Vec3 Position, Velocity;
        public readonly MotionMode Mode;
        public MotionState(Vec3 position, Vec3 velocity, MotionMode mode) { Position = position; Velocity = velocity; Mode = mode; }
    }
    public static class GroundMotion
    {
        public static bool TryStep(MotionState state, MotionInput input, MotionConfig config, out MotionState nextState, out MotionError error)
        {
            nextState = state;
            if (!IsValidConfig(config)) { error = MotionError.InvalidConfig; return false; }
            if (!state.Position.IsFinite() || !state.Velocity.IsFinite() || state.Position.Length() > config.PositionLimit) { error = MotionError.InvalidState; return false; }
            if (!IsFinite(input.MoveX) || !IsFinite(input.MoveZ) || !IsFinite(input.DeltaTime) || input.DeltaTime < 0.0 || input.DeltaTime > config.MaxDeltaTime) { error = MotionError.InvalidInput; return false; }
            double nLen = input.GroundNormal.Length();
            if (!input.GroundNormal.IsFinite() || !IsFinite(nLen) || nLen <= 1e-9 || input.GroundNormal.Y <= 0.0) { error = MotionError.InvalidNormal; return false; }
            if (input.DeltaTime == 0.0) { error = MotionError.None; return true; }
            Vec3 n = new Vec3(input.GroundNormal.X / nLen, input.GroundNormal.Y / nLen, input.GroundNormal.Z / nLen);
            bool sliding = n.Y < Math.Cos(config.MaxSlopeDegrees * Math.PI / 180.0);
            bool hasInput = false;
            Vec3 targetVel;
            if (sliding)
            {
                Vec3 slide = new Vec3(n.X * n.Y, -(1.0 - n.Y * n.Y), n.Z * n.Y);
                double sLen = slide.Length();
                double sScale = sLen > 1e-9 ? config.SlideSpeed / sLen : 0.0;
                targetVel = new Vec3(slide.X * sScale, slide.Y * sScale, slide.Z * sScale);
            }
            else
            {
                double inLen = Math.Sqrt(input.MoveX * input.MoveX + input.MoveZ * input.MoveZ);
                if (!IsFinite(inLen)) { error = MotionError.NumericOverflow; return false; }
                if (inLen <= config.DeadZone) { targetVel = new Vec3(0.0, 0.0, 0.0); }
                else
                {
                    hasInput = true;
                    double clamped = inLen > 1.0 ? 1.0 : inLen;
                    double dx = (input.MoveX / inLen) * clamped, dz = (input.MoveZ / inLen) * clamped;
                    double dy = -(dx * n.X + dz * n.Z) / n.Y;
                    double tLen = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    double speed = config.MaxSpeed * clamped * (dy > 1e-9 ? config.UphillScale : 1.0);
                    double scale = tLen > 1e-9 ? speed / tLen : 0.0;
                    targetVel = new Vec3(dx * scale, dy * scale, dz * scale);
                }
            }
            double rate = (sliding || hasInput) ? config.Acceleration : config.Deceleration;
            Vec3 diff = new Vec3(targetVel.X - state.Velocity.X, targetVel.Y - state.Velocity.Y, targetVel.Z - state.Velocity.Z);
            double dist = diff.Length(), dt = input.DeltaTime;
            Vec3 newVel, disp;
            if (dist <= 1e-12)
            {
                newVel = targetVel;
                disp = new Vec3(targetVel.X * dt, targetVel.Y * dt, targetVel.Z * dt);
            }
            else if (dt <= dist / rate)
            {
                double f = (rate * dt) / dist;
                newVel = new Vec3(state.Velocity.X + diff.X * f, state.Velocity.Y + diff.Y * f, state.Velocity.Z + diff.Z * f);
                disp = new Vec3((state.Velocity.X + newVel.X) * 0.5 * dt, (state.Velocity.Y + newVel.Y) * 0.5 * dt, (state.Velocity.Z + newVel.Z) * 0.5 * dt);
            }
            else
            {
                double tReach = dist / rate, rem = dt - tReach;
                newVel = targetVel;
                disp = new Vec3((state.Velocity.X + targetVel.X) * 0.5 * tReach + targetVel.X * rem, (state.Velocity.Y + targetVel.Y) * 0.5 * tReach + targetVel.Y * rem, (state.Velocity.Z + targetVel.Z) * 0.5 * tReach + targetVel.Z * rem);
            }
            Vec3 newPos = new Vec3(state.Position.X + disp.X, state.Position.Y + disp.Y, state.Position.Z + disp.Z);
            if (!newPos.IsFinite() || !newVel.IsFinite() || newPos.Length() > config.PositionLimit) { error = MotionError.NumericOverflow; return false; }
            MotionMode mode = sliding ? MotionMode.Sliding : (newVel.LengthSquared() <= 1e-18 ? MotionMode.Idle : MotionMode.Walking);
            nextState = new MotionState(newPos, newVel, mode);
            error = MotionError.None;
            return true;
        }
        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        private static bool IsValidConfig(MotionConfig c)
        {
            return IsFinite(c.MaxSpeed) && c.MaxSpeed > 0.0 && IsFinite(c.Acceleration) && c.Acceleration > 0.0
                && IsFinite(c.Deceleration) && c.Deceleration > 0.0 && IsFinite(c.MaxSlopeDegrees) && c.MaxSlopeDegrees > 0.0 && c.MaxSlopeDegrees < 89.0
                && IsFinite(c.UphillScale) && c.UphillScale > 0.0 && c.UphillScale <= 1.0 && IsFinite(c.SlideSpeed) && c.SlideSpeed >= 0.0
                && IsFinite(c.DeadZone) && c.DeadZone >= 0.0 && c.DeadZone < 1.0 && IsFinite(c.MaxDeltaTime) && c.MaxDeltaTime > 0.0 && IsFinite(c.PositionLimit) && c.PositionLimit > 0.0;
        }
    }
}
