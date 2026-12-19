using System;

namespace StarGate.Proposals.G063
{
    public enum RuinStatus { Locked = 0, ClueRetained = 1, Unlocked = 2 }
    public enum RuinError { None = 0, InvalidConfig = 1, InvalidInput = 2, Overflow = 3 }

    public sealed class RuinConfig
    {
        public readonly string RuinId, ClueKey;
        public readonly int ChunkSize, MaxWaterY, MaxTerrainY, MinExcavation;

        public RuinConfig(string ruinId, string clueKey, int chunkSize, int maxWaterY, int maxTerrainY, int minExcavation)
        {
            RuinId = ruinId;
            ClueKey = clueKey;
            ChunkSize = chunkSize;
            MaxWaterY = maxWaterY;
            MaxTerrainY = maxTerrainY;
            MinExcavation = minExcavation;
        }

        public bool IsValid()
        {
            return !string.IsNullOrEmpty(RuinId) && !string.IsNullOrEmpty(ClueKey) && ChunkSize > 0 && MinExcavation >= 0;
        }
    }

    public struct RuinInput
    {
        public int LocalX, LocalZ, BaseWaterY, WaterDeltaY, BaseTerrainY, TerrainDeltaY;
        public bool InspectClue;
    }

    public struct RuinState
    {
        public RuinStatus Status;
        public bool HasClue;
        public string RetainedClueKey;
        public int LastWaterY, LastTerrainY, AppliedCount;
    }

    public struct RuinResult
    {
        public RuinError Error;
        public bool Changed;
        public RuinState State;
    }

    public static class SecretClueMachine
    {
        public static RuinState CreateInitial(int waterY, int terrainY)
        {
            return new RuinState { Status = RuinStatus.Locked, RetainedClueKey = "", LastWaterY = waterY, LastTerrainY = terrainY };
        }

        public static RuinResult Evaluate(RuinConfig config, RuinState current, RuinInput input)
        {
            if (config == null || !config.IsValid())
                return new RuinResult { Error = RuinError.InvalidConfig, State = current };
            if (input.LocalX < 0 || input.LocalX >= config.ChunkSize || input.LocalZ < 0 || input.LocalZ >= config.ChunkSize)
                return new RuinResult { Error = RuinError.InvalidInput, State = current };

            long waterLong = (long)input.BaseWaterY + (long)input.WaterDeltaY;
            long terrainLong = (long)input.BaseTerrainY + (long)input.TerrainDeltaY;
            long excavLong = -(long)input.TerrainDeltaY;
            if (waterLong < int.MinValue || waterLong > int.MaxValue || terrainLong < int.MinValue || terrainLong > int.MaxValue)
                return new RuinResult { Error = RuinError.Overflow, State = current };

            int waterY = (int)waterLong;
            int terrainY = (int)terrainLong;
            bool waterOk = waterY <= config.MaxWaterY;
            bool terrainOk = terrainY <= config.MaxTerrainY && excavLong >= (long)config.MinExcavation;
            bool hasClue = current.HasClue || input.InspectClue || (waterOk && excavLong > 0L);
            string curKey = current.RetainedClueKey ?? "";
            string clueKey = hasClue ? (string.IsNullOrEmpty(curKey) ? config.ClueKey : curKey) : "";
            bool unlocked = current.Status == RuinStatus.Unlocked || (hasClue && waterOk && terrainOk);
            RuinStatus nextStatus = unlocked ? RuinStatus.Unlocked : (hasClue ? RuinStatus.ClueRetained : RuinStatus.Locked);

            if (nextStatus == current.Status && hasClue == current.HasClue && clueKey == curKey && waterY == current.LastWaterY && terrainY == current.LastTerrainY)
                return new RuinResult { Error = RuinError.None, Changed = false, State = current };
            if (current.AppliedCount == int.MaxValue)
                return new RuinResult { Error = RuinError.Overflow, State = current };

            RuinState next = new RuinState
            {
                Status = nextStatus,
                HasClue = hasClue,
                RetainedClueKey = clueKey,
                LastWaterY = waterY,
                LastTerrainY = terrainY,
                AppliedCount = current.AppliedCount + 1
            };
            return new RuinResult { Error = RuinError.None, Changed = true, State = next };
        }
    }
}
