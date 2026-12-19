using System;
using System.Collections.Generic;

namespace StarGate.Proposals.RecipePlanner
{
    public enum PlanStatus { Ok, MissingMaterials, CycleDetected, Overflow, LimitExceeded, InvalidInput }

    public sealed class Recipe
    {
        public readonly string OutputId;
        public readonly int OutputYield;
        public readonly Dictionary<string, int> Inputs;
        public Recipe(string outputId, int outputYield, Dictionary<string, int> inputs)
        {
            OutputId = outputId;
            OutputYield = outputYield;
            Inputs = inputs;
        }
    }

    public sealed class PlanLimits
    {
        public int MaxDepth;
        public int MaxNodes;
        public int MaxBatch;
        public PlanLimits(int maxDepth, int maxNodes, int maxBatch)
        {
            MaxDepth = maxDepth;
            MaxNodes = maxNodes;
            MaxBatch = maxBatch;
        }
        public static PlanLimits Default() { return new PlanLimits(32, 4096, 100000); }
    }

    public sealed class PlanResult
    {
        public readonly PlanStatus Status;
        public readonly Dictionary<string, int> Consumed;
        public readonly Dictionary<string, int> Missing;
        public readonly Dictionary<string, int> CraftBatches;
        public readonly Dictionary<string, int> Surplus;
        public PlanResult(PlanStatus status, Dictionary<string, int> consumed, Dictionary<string, int> missing, Dictionary<string, int> craftBatches, Dictionary<string, int> surplus)
        {
            Status = status;
            Consumed = consumed;
            Missing = missing;
            CraftBatches = craftBatches;
            Surplus = surplus;
        }
        public static PlanResult Fail(PlanStatus status, Dictionary<string, int> missing)
        {
            return new PlanResult(status, new Dictionary<string, int>(), missing ?? new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>());
        }
    }

    public static class RecipePlanner
    {
        public static PlanResult Plan(string targetId, int targetCount, Dictionary<string, Recipe> recipes, Dictionary<string, int> inventory, HashSet<string> lockedItems, PlanLimits limits)
        {
            PlanLimits lim = limits ?? PlanLimits.Default();
            if (string.IsNullOrEmpty(targetId) || targetCount <= 0 || targetCount > lim.MaxBatch || lim.MaxDepth <= 0 || lim.MaxNodes <= 0 || recipes == null || inventory == null)
                return PlanResult.Fail(PlanStatus.InvalidInput, null);
            Dictionary<string, int> invPool = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> kv in inventory)
            {
                if (kv.Value < 0) return PlanResult.Fail(PlanStatus.InvalidInput, null);
                if (lockedItems == null || !lockedItems.Contains(kv.Key)) invPool[kv.Key] = kv.Value;
            }
            Dictionary<string, int> craftedPool = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> consumed = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> missing = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> batches = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> visiting = new HashSet<string>(StringComparer.Ordinal);
            int nodes = 0;
            PlanStatus st = Expand(targetId, targetCount, 0, recipes, invPool, craftedPool, consumed, missing, batches, visiting, lim, ref nodes);
            if (st != PlanStatus.Ok) return PlanResult.Fail(st, null);
            if (missing.Count > 0) return PlanResult.Fail(PlanStatus.MissingMaterials, missing);
            Dictionary<string, int> surplus = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> kv in craftedPool)
                if (kv.Value > 0) surplus[kv.Key] = kv.Value;
            return new PlanResult(PlanStatus.Ok, consumed, missing, batches, surplus);
        }

        private static PlanStatus Expand(string id, int need, int depth, Dictionary<string, Recipe> recipes, Dictionary<string, int> invPool, Dictionary<string, int> craftedPool, Dictionary<string, int> consumed, Dictionary<string, int> missing, Dictionary<string, int> batches, HashSet<string> visiting, PlanLimits lim, ref int nodes)
        {
            if (depth > lim.MaxDepth || ++nodes > lim.MaxNodes) return PlanStatus.LimitExceeded;
            int rem = need;
            if (depth > 0)
            {
                rem = Take(craftedPool, id, rem);
                int fromInv = rem - Take(invPool, id, rem);
                if (fromInv > 0)
                {
                    if (!AddSafe(consumed, id, fromInv)) return PlanStatus.Overflow;
                    rem -= fromInv;
                }
                if (rem == 0) return PlanStatus.Ok;
            }
            Recipe r;
            if (!recipes.TryGetValue(id, out r))
                return AddSafe(missing, id, rem) ? PlanStatus.Ok : PlanStatus.Overflow;
            if (r == null || r.OutputYield <= 0 || r.Inputs == null) return PlanStatus.InvalidInput;
            if (!visiting.Add(id)) return PlanStatus.CycleDetected;
            int count = (rem - 1) / r.OutputYield + 1;
            long prodLong = (long)count * (long)r.OutputYield;
            if (prodLong > int.MaxValue) { visiting.Remove(id); return PlanStatus.Overflow; }
            List<string> keys = new List<string>(r.Inputs.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                int perBatch = r.Inputs[keys[i]];
                if (perBatch <= 0) { visiting.Remove(id); return PlanStatus.InvalidInput; }
                long reqLong = (long)count * (long)perBatch;
                if (reqLong > int.MaxValue) { visiting.Remove(id); return PlanStatus.Overflow; }
                PlanStatus sub = Expand(keys[i], (int)reqLong, depth + 1, recipes, invPool, craftedPool, consumed, missing, batches, visiting, lim, ref nodes);
                if (sub != PlanStatus.Ok) { visiting.Remove(id); return sub; }
            }
            visiting.Remove(id);
            if (!AddSafe(batches, id, count)) return PlanStatus.Overflow;
            int extra = (int)prodLong - rem;
            if (extra > 0 && !AddSafe(craftedPool, id, extra)) return PlanStatus.Overflow;
            return PlanStatus.Ok;
        }

        private static int Take(Dictionary<string, int> pool, string id, int need)
        {
            int have;
            if (need <= 0 || !pool.TryGetValue(id, out have) || have <= 0) return need;
            int used = have < need ? have : need;
            pool[id] = have - used;
            return need - used;
        }

        private static bool AddSafe(Dictionary<string, int> map, string id, int delta)
        {
            int cur;
            map.TryGetValue(id, out cur);
            long sum = (long)cur + (long)delta;
            if (sum > int.MaxValue || sum < 0) return false;
            map[id] = (int)sum;
            return true;
        }
    }
}
