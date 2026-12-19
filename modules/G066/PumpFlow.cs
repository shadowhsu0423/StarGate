using System;

namespace StarGate.Proposals.G066
{
    public enum PumpError { None = 0, InvalidConfig = 1, NegativeState = 2, NegativeInput = 3, Overflow = 4 }

    public struct PumpConfig
    {
        public readonly int MaxFlowPerTick, EnergyPerUnit, OutputCapacity;
        public PumpConfig(int maxFlowPerTick, int energyPerUnit, int outputCapacity)
        {
            MaxFlowPerTick = maxFlowPerTick; EnergyPerUnit = energyPerUnit; OutputCapacity = outputCapacity;
        }
    }

    public struct PumpState
    {
        public readonly int SourceFluid, EnergyStored, OutputFluid;
        public readonly long TotalPumped;
        public PumpState(int sourceFluid, int energyStored, int outputFluid, long totalPumped)
        {
            SourceFluid = sourceFluid; EnergyStored = energyStored; OutputFluid = outputFluid; TotalPumped = totalPumped;
        }
    }

    public struct PumpTickInput
    {
        public readonly int AddedEnergy, Ticks;
        public PumpTickInput(int addedEnergy, int ticks)
        {
            AddedEnergy = addedEnergy; Ticks = ticks;
        }
    }

    public struct PumpStepResult
    {
        public readonly PumpError Error;
        public readonly PumpState NextState;
        public readonly int Pumped, EnergyConsumed;
        public readonly bool EnergyShortage, SourceDepleted;
        public bool Ok { get { return Error == PumpError.None; } }
        public PumpStepResult(PumpError error, PumpState nextState, int pumped, int energyConsumed, bool energyShortage, bool sourceDepleted)
        {
            Error = error; NextState = nextState; Pumped = pumped;
            EnergyConsumed = energyConsumed; EnergyShortage = energyShortage; SourceDepleted = sourceDepleted;
        }
    }

    public static class PumpFlow
    {
        public static PumpStepResult Step(PumpConfig config, PumpState state, PumpTickInput input)
        {
            if (config.MaxFlowPerTick <= 0 || config.EnergyPerUnit < 0 || config.OutputCapacity < 0)
                return Fail(state, PumpError.InvalidConfig);
            if (state.SourceFluid < 0 || state.EnergyStored < 0 || state.OutputFluid < 0 || state.TotalPumped < 0)
                return Fail(state, PumpError.NegativeState);
            if (state.OutputFluid > config.OutputCapacity)
                return Fail(state, PumpError.Overflow);
            if (input.AddedEnergy < 0 || input.Ticks < 0)
                return Fail(state, PumpError.NegativeInput);
            long totalEnergy = (long)state.EnergyStored + (long)input.AddedEnergy;
            if (totalEnergy > int.MaxValue)
                return Fail(state, PumpError.Overflow);

            long maxByRate = (long)config.MaxFlowPerTick * (long)input.Ticks;
            long freeSpace = (long)config.OutputCapacity - (long)state.OutputFluid;
            long desired = Math.Min(maxByRate, Math.Min((long)state.SourceFluid, freeSpace));
            long maxByEnergy = config.EnergyPerUnit == 0 ? desired : totalEnergy / (long)config.EnergyPerUnit;
            long pumpedLong = Math.Min(desired, maxByEnergy);
            long energyUsedLong = pumpedLong * (long)config.EnergyPerUnit;
            if (state.TotalPumped > long.MaxValue - pumpedLong)
                return Fail(state, PumpError.Overflow);

            int pumped = (int)pumpedLong;
            int energyUsed = (int)energyUsedLong;
            PumpState next = new PumpState(state.SourceFluid - pumped, (int)(totalEnergy - energyUsedLong), state.OutputFluid + pumped, state.TotalPumped + pumpedLong);
            return new PumpStepResult(PumpError.None, next, pumped, energyUsed, pumpedLong < desired, next.SourceFluid == 0);
        }

        private static PumpStepResult Fail(PumpState state, PumpError error)
        {
            return new PumpStepResult(error, state, 0, 0, false, state.SourceFluid == 0);
        }
    }
}
