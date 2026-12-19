using System;

namespace StarGate.Proposals.G043
{
    public enum ClockStatus { Ok = 0, InvalidConfig = 1, InvalidState = 2, NegativeDelta = 3, Overflow = 4 }

    public struct ClockConfig
    {
        public readonly long FixedStepMicros;
        public readonly long MaxFrameDeltaMicros;
        public readonly int MaxStepsPerUpdate;

        public ClockConfig(long fixedStepMicros, long maxFrameDeltaMicros, int maxStepsPerUpdate)
        {
            FixedStepMicros = fixedStepMicros;
            MaxFrameDeltaMicros = maxFrameDeltaMicros;
            MaxStepsPerUpdate = maxStepsPerUpdate;
        }

        public bool IsValid()
        {
            return FixedStepMicros > 0 && MaxFrameDeltaMicros >= FixedStepMicros && MaxStepsPerUpdate > 0;
        }
    }

    public struct ClockState
    {
        public readonly long AccumulatorMicros;
        public readonly long TotalSteps;
        public readonly bool IsPaused;

        public ClockState(long accumulatorMicros, long totalSteps, bool isPaused)
        {
            AccumulatorMicros = accumulatorMicros;
            TotalSteps = totalSteps;
            IsPaused = isPaused;
        }
    }

    public struct StepResult
    {
        public readonly ClockStatus Status;
        public readonly ClockState NextState;
        public readonly int StepsToRun;
        public readonly bool WasPaused;
        public readonly bool WasCapped;
        public readonly double InterpolationAlpha;

        public StepResult(ClockStatus status, ClockState nextState, int stepsToRun, bool wasPaused, bool wasCapped, double interpolationAlpha)
        {
            Status = status;
            NextState = nextState;
            StepsToRun = stepsToRun;
            WasPaused = wasPaused;
            WasCapped = wasCapped;
            InterpolationAlpha = interpolationAlpha;
        }
    }

    public static class ClockStep
    {
        public static ClockState CreateInitial(bool startPaused)
        {
            return new ClockState(0, 0, startPaused);
        }

        public static ClockState SetPaused(ClockState state, bool paused)
        {
            return state.IsPaused == paused ? state : new ClockState(state.AccumulatorMicros, state.TotalSteps, paused);
        }

        public static StepResult Advance(ClockConfig config, ClockState state, long deltaMicros)
        {
            if (!config.IsValid()) return Fail(ClockStatus.InvalidConfig, state, 0.0);
            if (state.AccumulatorMicros < 0 || state.TotalSteps < 0) return Fail(ClockStatus.InvalidState, state, 0.0);
            double currentAlpha = ComputeAlpha(config, state.AccumulatorMicros);
            if (deltaMicros < 0) return Fail(ClockStatus.NegativeDelta, state, currentAlpha);
            if (state.IsPaused) return new StepResult(ClockStatus.Ok, state, 0, true, false, currentAlpha);
            bool capped = deltaMicros > config.MaxFrameDeltaMicros;
            long effectiveDelta = capped ? config.MaxFrameDeltaMicros : deltaMicros;
            if (effectiveDelta > long.MaxValue - state.AccumulatorMicros) return Fail(ClockStatus.Overflow, state, currentAlpha);
            long totalAccum = state.AccumulatorMicros + effectiveDelta;
            long rawSteps = totalAccum / config.FixedStepMicros;
            int stepsToRun = rawSteps > config.MaxStepsPerUpdate ? config.MaxStepsPerUpdate : (int)rawSteps;
            long nextAccum = rawSteps > config.MaxStepsPerUpdate ? 0 : totalAccum - (rawSteps * config.FixedStepMicros);
            if (rawSteps > config.MaxStepsPerUpdate) capped = true;
            if (stepsToRun > long.MaxValue - state.TotalSteps) return Fail(ClockStatus.Overflow, state, currentAlpha);
            ClockState next = new ClockState(nextAccum, state.TotalSteps + stepsToRun, false);
            return new StepResult(ClockStatus.Ok, next, stepsToRun, false, capped, ComputeAlpha(config, nextAccum));
        }

        private static StepResult Fail(ClockStatus status, ClockState state, double alpha)
        {
            return new StepResult(status, state, 0, state.IsPaused, false, alpha);
        }

        private static double ComputeAlpha(ClockConfig config, long accumulatorMicros)
        {
            if (accumulatorMicros <= 0) return 0.0;
            double alpha = (double)accumulatorMicros / (double)config.FixedStepMicros;
            return alpha > 1.0 ? 1.0 : alpha;
        }
    }
}
