using System;

namespace StarGate.Proposals.G036
{
    public enum TreeStatus { Growing, Mature, Stalled, Uprooted }
    public enum TreeError { None, InvalidConfig, InvalidInput, DuplicateTick, InvalidTick, NotMature, NoGround }

    public struct TreeConfig
    {
        public readonly int MinLight, MinHeadroom, MinCanopyRadius, StageTicks, MaxStage, HarvestYield;
        public TreeConfig(int minLight, int minHeadroom, int minCanopyRadius, int stageTicks, int maxStage, int harvestYield)
        {
            MinLight = minLight; MinHeadroom = minHeadroom; MinCanopyRadius = minCanopyRadius;
            StageTicks = stageTicks; MaxStage = maxStage; HarvestYield = harvestYield;
        }
    }

    public struct TreeEnv
    {
        public readonly bool HasGround;
        public readonly int LightLevel, Headroom, CanopyClearance;
        public TreeEnv(bool hasGround, int lightLevel, int headroom, int canopyClearance)
        {
            HasGround = hasGround; LightLevel = lightLevel;
            Headroom = headroom; CanopyClearance = canopyClearance;
        }
    }

    public struct TreeState
    {
        public readonly TreeStatus Status;
        public readonly int Stage;
        public readonly long Progress, LastTickId;
        public TreeState(TreeStatus status, int stage, long progress, long lastTickId)
        {
            Status = status; Stage = stage; Progress = progress; LastTickId = lastTickId;
        }
    }

    public struct TreeResult
    {
        public readonly TreeState State;
        public readonly TreeError Error;
        public readonly int Yield;
        public readonly bool UprootedNow;
        public TreeResult(TreeState state, TreeError error, int yield, bool uprootedNow)
        {
            State = state; Error = error; Yield = yield; UprootedNow = uprootedNow;
        }
    }

    public static class TreeGrowth
    {
        public static bool IsValidConfig(TreeConfig config)
        {
            return config.MinLight >= 0 && config.MinHeadroom >= 0 && config.MinCanopyRadius >= 0
                && config.StageTicks > 0 && config.MaxStage > 0 && config.HarvestYield > 0;
        }
        public static bool IsValidEnv(TreeEnv env)
        {
            return env.LightLevel >= 0 && env.Headroom >= 0 && env.CanopyClearance >= 0;
        }
        public static TreeResult TryPlant(TreeConfig config, TreeEnv env, long tickId)
        {
            TreeState empty = new TreeState(TreeStatus.Uprooted, 0, 0L, tickId);
            if (!IsValidConfig(config)) return new TreeResult(empty, TreeError.InvalidConfig, 0, false);
            if (!IsValidEnv(env) || tickId < 0L) return new TreeResult(empty, TreeError.InvalidInput, 0, false);
            if (!env.HasGround) return new TreeResult(empty, TreeError.NoGround, 0, false);
            TreeStatus init = CanGrow(config, env) ? TreeStatus.Growing : TreeStatus.Stalled;
            return new TreeResult(new TreeState(init, 0, 0L, tickId), TreeError.None, 0, false);
        }
        public static TreeResult Step(TreeState state, TreeConfig config, TreeEnv env, int deltaTicks, long tickId)
        {
            if (!IsValidConfig(config)) return new TreeResult(state, TreeError.InvalidConfig, 0, false);
            if (!IsValidEnv(env) || deltaTicks <= 0 || state.Progress < 0L || state.Stage < 0)
                return new TreeResult(state, TreeError.InvalidInput, 0, false);
            if (tickId == state.LastTickId) return new TreeResult(state, TreeError.DuplicateTick, 0, false);
            if (tickId < state.LastTickId) return new TreeResult(state, TreeError.InvalidTick, 0, false);
            if (state.Status == TreeStatus.Uprooted)
                return new TreeResult(new TreeState(TreeStatus.Uprooted, state.Stage, state.Progress, tickId), TreeError.None, 0, false);
            if (!env.HasGround)
                return new TreeResult(new TreeState(TreeStatus.Uprooted, state.Stage, state.Progress, tickId), TreeError.None, 0, true);
            if (state.Status == TreeStatus.Mature)
                return new TreeResult(new TreeState(TreeStatus.Mature, state.Stage, state.Progress, tickId), TreeError.None, 0, false);
            if (!CanGrow(config, env))
                return new TreeResult(new TreeState(TreeStatus.Stalled, state.Stage, state.Progress, tickId), TreeError.None, 0, false);
            long totalNeed = (long)config.StageTicks * (long)config.MaxStage;
            long baseProg = state.Progress > totalNeed ? totalNeed : state.Progress;
            long nextProg = baseProg + (long)deltaTicks;
            if (nextProg > totalNeed) nextProg = totalNeed;
            int nextStage = (int)(nextProg / config.StageTicks);
            TreeStatus nextStatus = nextStage >= config.MaxStage ? TreeStatus.Mature : TreeStatus.Growing;
            return new TreeResult(new TreeState(nextStatus, nextStage, nextProg, tickId), TreeError.None, 0, false);
        }
        public static TreeResult Harvest(TreeState state, TreeConfig config, long tickId)
        {
            if (!IsValidConfig(config)) return new TreeResult(state, TreeError.InvalidConfig, 0, false);
            if (tickId == state.LastTickId) return new TreeResult(state, TreeError.DuplicateTick, 0, false);
            if (tickId < state.LastTickId) return new TreeResult(state, TreeError.InvalidTick, 0, false);
            if (state.Status != TreeStatus.Mature) return new TreeResult(state, TreeError.NotMature, 0, false);
            return new TreeResult(new TreeState(TreeStatus.Growing, 0, 0L, tickId), TreeError.None, config.HarvestYield, false);
        }
        private static bool CanGrow(TreeConfig config, TreeEnv env)
        {
            return env.LightLevel >= config.MinLight && env.Headroom >= config.MinHeadroom && env.CanopyClearance >= config.MinCanopyRadius;
        }
    }
}
