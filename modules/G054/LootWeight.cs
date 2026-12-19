using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G054
{
    public enum LootStatus
    {
        Ok = 0, InvalidPool = 1, InvalidCount = 2,
        InvalidTarget = 3, EmptyEligiblePool = 4, WeightOverflow = 5
    }

    public sealed class LootEntry
    {
        public readonly string ItemKey;
        public readonly long Weight;
        public readonly int RequiredMask;
        public readonly int ForbiddenMask;

        public LootEntry(string itemKey, long weight, int requiredMask, int forbiddenMask)
        {
            ItemKey = itemKey;
            Weight = weight;
            RequiredMask = requiredMask;
            ForbiddenMask = forbiddenMask;
        }
    }

    public static class LootRoller
    {
        public static ulong NextRandom(ulong seed, out ulong value)
        {
            ulong next = unchecked(seed + 0x9E3779B97F4A7C15UL);
            ulong z = next;
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
            value = z ^ (z >> 31);
            return next;
        }

        public static bool TryRollSingle(
            IList<LootEntry> entries, int conditionMask, ulong seed,
            out string itemKey, out ulong nextSeed, out LootStatus status)
        {
            itemKey = null;
            List<string> buf = new List<string>(1);
            if (!TryRollBatch(entries, conditionMask, seed, 1, buf, out nextSeed, out status)) return false;
            itemKey = buf[0];
            return true;
        }

        public static bool TryRollBatch(
            IList<LootEntry> entries, int conditionMask, ulong seed, int count,
            List<string> target, out ulong nextSeed, out LootStatus status)
        {
            nextSeed = seed;
            if (target == null) { status = LootStatus.InvalidTarget; return false; }
            if (count < 0) { status = LootStatus.InvalidCount; return false; }
            if (entries == null || entries.Count == 0) { status = LootStatus.InvalidPool; return false; }

            List<LootEntry> eligible = new List<LootEntry>(entries.Count);
            long totalWeight = 0L;
            for (int i = 0; i < entries.Count; i++)
            {
                LootEntry e = entries[i];
                if (e == null || string.IsNullOrWhiteSpace(e.ItemKey) || e.Weight < 0L)
                { status = LootStatus.InvalidPool; return false; }
                if ((conditionMask & e.RequiredMask) != e.RequiredMask || (conditionMask & e.ForbiddenMask) != 0) continue;
                if (e.Weight == 0L) continue;
                if (long.MaxValue - totalWeight < e.Weight) { status = LootStatus.WeightOverflow; return false; }
                totalWeight += e.Weight;
                eligible.Add(e);
            }

            if (count == 0) { status = LootStatus.Ok; return true; }
            if (totalWeight <= 0L) { status = LootStatus.EmptyEligiblePool; return false; }

            string[] staged = new string[count];
            ulong state = seed;
            ulong total = (ulong)totalWeight;
            ulong threshold = unchecked(0UL - total) % total;
            for (int i = 0; i < count; i++)
            {
                ulong draw;
                do { state = NextRandom(state, out draw); } while (draw < threshold);
                staged[i] = SelectEntry(eligible, (long)(draw % total));
            }
            target.AddRange(staged);
            nextSeed = state;
            status = LootStatus.Ok;
            return true;
        }

        private static string SelectEntry(List<LootEntry> eligible, long pick)
        {
            long acc = 0L;
            for (int i = 0; i < eligible.Count; i++)
            {
                acc += eligible[i].Weight;
                if (pick < acc) return eligible[i].ItemKey;
            }
            return eligible[eligible.Count - 1].ItemKey;
        }
    }
}
