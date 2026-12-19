using System;

namespace StarGate.Proposals.G073
{
    public enum CraftStatus
    {
        Success, InvalidState, InvalidRecipe, InvalidRequest, DuplicateRequest,
        InsufficientMaterial, InsufficientEnergy, ByproductStorageFull, MainStorageFull, Overflow
    }

    public sealed class ByproductRecipe
    {
        public string InputKey { get; private set; }
        public int InputPerBatch { get; private set; }
        public int EnergyPerBatch { get; private set; }
        public string MainOutputKey { get; private set; }
        public int MainOutputPerBatch { get; private set; }
        public string ByproductKey { get; private set; }
        public int ByproductPerBatch { get; private set; }

        public ByproductRecipe(string inputKey, int inputPerBatch, int energyPerBatch,
            string mainOutputKey, int mainOutputPerBatch, string byproductKey, int byproductPerBatch)
        {
            InputKey = inputKey;
            InputPerBatch = inputPerBatch;
            EnergyPerBatch = energyPerBatch;
            MainOutputKey = mainOutputKey;
            MainOutputPerBatch = mainOutputPerBatch;
            ByproductKey = byproductKey;
            ByproductPerBatch = byproductPerBatch;
        }
    }

    public sealed class FactoryState
    {
        public int InputCount { get; private set; }
        public int Energy { get; private set; }
        public int MainOutputCount { get; private set; }
        public int MainCapacity { get; private set; }
        public int ByproductCount { get; private set; }
        public int ByproductCapacity { get; private set; }
        public long LastRequestId { get; private set; }

        public FactoryState(int inputCount, int energy, int mainOutputCount, int mainCapacity,
            int byproductCount, int byproductCapacity, long lastRequestId)
        {
            InputCount = inputCount;
            Energy = energy;
            MainOutputCount = mainOutputCount;
            MainCapacity = mainCapacity;
            ByproductCount = byproductCount;
            ByproductCapacity = byproductCapacity;
            LastRequestId = lastRequestId;
        }

        public FactoryState DrainByproduct(int amount)
        {
            int next = amount <= 0 ? ByproductCount : (amount >= ByproductCount ? 0 : ByproductCount - amount);
            return new FactoryState(InputCount, Energy, MainOutputCount, MainCapacity, next, ByproductCapacity, LastRequestId);
        }
    }

    public sealed class CraftResult
    {
        public CraftStatus Status { get; private set; }
        public FactoryState NextState { get; private set; }

        public CraftResult(CraftStatus status, FactoryState nextState)
        {
            Status = status;
            NextState = nextState;
        }
    }

    public static class ByproductProcessor
    {
        public static CraftResult TryProcess(FactoryState state, ByproductRecipe recipe, int batchCount, long requestId)
        {
            if (state == null || state.InputCount < 0 || state.Energy < 0 ||
                state.MainOutputCount < 0 || state.MainCapacity < 0 ||
                state.ByproductCount < 0 || state.ByproductCapacity < 0)
                return new CraftResult(CraftStatus.InvalidState, state);
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.InputKey) ||
                string.IsNullOrWhiteSpace(recipe.MainOutputKey) ||
                string.IsNullOrWhiteSpace(recipe.ByproductKey) ||
                recipe.InputPerBatch <= 0 || recipe.EnergyPerBatch < 0 ||
                recipe.MainOutputPerBatch <= 0 || recipe.ByproductPerBatch < 0)
                return new CraftResult(CraftStatus.InvalidRecipe, state);
            if (batchCount <= 0 || requestId <= 0)
                return new CraftResult(CraftStatus.InvalidRequest, state);
            if (requestId == state.LastRequestId)
                return new CraftResult(CraftStatus.DuplicateRequest, state);
            long needIn = (long)batchCount * recipe.InputPerBatch;
            long needEn = (long)batchCount * recipe.EnergyPerBatch;
            long addMain = (long)batchCount * recipe.MainOutputPerBatch;
            long addBy = (long)batchCount * recipe.ByproductPerBatch;
            if (needIn > int.MaxValue || needEn > int.MaxValue ||
                addMain > int.MaxValue || addBy > int.MaxValue ||
                (long)state.MainOutputCount + addMain > int.MaxValue ||
                (long)state.ByproductCount + addBy > int.MaxValue)
                return new CraftResult(CraftStatus.Overflow, state);
            if (state.InputCount < needIn)
                return new CraftResult(CraftStatus.InsufficientMaterial, state);
            if (state.Energy < needEn)
                return new CraftResult(CraftStatus.InsufficientEnergy, state);
            if (state.ByproductCount + addBy > state.ByproductCapacity)
                return new CraftResult(CraftStatus.ByproductStorageFull, state);
            if (state.MainOutputCount + addMain > state.MainCapacity)
                return new CraftResult(CraftStatus.MainStorageFull, state);
            FactoryState next = new FactoryState(
                state.InputCount - (int)needIn, state.Energy - (int)needEn,
                state.MainOutputCount + (int)addMain, state.MainCapacity,
                state.ByproductCount + (int)addBy, state.ByproductCapacity, requestId);
            return new CraftResult(CraftStatus.Success, next);
        }
    }
}
