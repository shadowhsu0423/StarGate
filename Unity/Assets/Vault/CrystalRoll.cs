using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StarGate.Business.Loot
{
    public enum CrystalQuality { Common, Rare, Epic }

    public sealed class AffixDef
    {
        public readonly string Id, Group;
        public readonly int Weight, Min, Max;
        public readonly CrystalQuality Tier;

        public AffixDef(string id, string group, int weight, CrystalQuality tier, int min, int max)
        {
            Id = id;
            Group = group;
            Weight = weight;
            Tier = tier;
            Min = min;
            Max = max;
        }
    }

    public sealed class AffixRoll
    {
        public readonly string Id, Group;
        public readonly int Value;

        internal AffixRoll(AffixDef def, int value)
        {
            Id = def.Id;
            Group = def.Group;
            Value = value;
        }
    }

    public sealed class RollResult
    {
        public readonly string Error;
        public readonly bool PoolExhausted;
        public readonly ReadOnlyCollection<AffixRoll> Affixes;
        public bool Ok { get { return Error == null; } }

        internal RollResult(string error, bool exhausted, AffixRoll[] items)
        {
            Error = error;
            PoolExhausted = exhausted;
            Affixes = Array.AsReadOnly(items);
        }
    }

    public static class CrystalRoll
    {
        private static RollResult Fail(string error)
        {
            return new RollResult(error, false, new AffixRoll[0]);
        }

        private static bool Valid(CrystalQuality tier)
        {
            return (int)tier >= 0 && (int)tier <= 2;
        }

        // The caller must keep the ordered pool stable for a given version.
        public static RollResult Roll(uint seed, string encounter, CrystalQuality quality,
                                      uint version, AffixDef[] pool)
        {
            if (String.IsNullOrWhiteSpace(encounter)) return Fail("invalid_encounter");
            if (!Valid(quality)) return Fail("invalid_quality");
            if (pool == null) return Fail("missing_pool");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<AffixDef>();
            foreach (AffixDef d in pool)
            {
                if (d == null || String.IsNullOrWhiteSpace(d.Id) ||
                    String.IsNullOrWhiteSpace(d.Group)) return Fail("invalid_affix");
                if (d.Min > d.Max) return Fail("invalid_range");
                if (!Valid(d.Tier)) return Fail("invalid_tier");
                if (d.Weight < 0) return Fail("invalid_weight");
                if (!ids.Add(d.Id)) return Fail("duplicate_id");
                if (d.Weight > 0 && (int)d.Tier <= (int)quality) candidates.Add(d);
            }

            ulong state = seed;
            unchecked
            {
                foreach (char c in encounter) state = (state ^ c) * 1099511628211UL;
                state = (state ^ (uint)quality) * 1099511628211UL;
                state = (state ^ version) * 1099511628211UL;
            }

            int slots = 1 + (int)quality;
            var result = new List<AffixRoll>();
            while (result.Count < slots && candidates.Count > 0)
            {
                // Count and each weight are at most Int32.MaxValue. Total < 2^62.
                ulong total = 0;
                foreach (AffixDef d in candidates) total += (ulong)d.Weight;
                ulong ticket;
                if (!Sample(ref state, total, out ticket)) return Fail("sample_limit");
                int index = 0;
                while (ticket >= (ulong)candidates[index].Weight)
                {
                    ticket -= (ulong)candidates[index].Weight;
                    index++;
                }
                AffixDef chosen = candidates[index];
                ulong width = (ulong)((long)chosen.Max - chosen.Min + 1L);
                ulong offset;
                if (!Sample(ref state, width, out offset)) return Fail("sample_limit");
                result.Add(new AffixRoll(chosen, (int)(chosen.Min + (long)offset)));
                candidates.RemoveAll(x => x.Group == chosen.Group);
            }
            return new RollResult(null, result.Count < slots, result.ToArray());
        }

        // SplitMix64 with bounded rejection of the incomplete residue cycle.
        private static bool Sample(ref ulong state, ulong bound, out ulong value)
        {
            unchecked
            {
                ulong skip = (0UL - bound) % bound;
                for (int attempt = 0; attempt < 64; attempt++)
                {
                    state += 0x9E3779B97F4A7C15UL;
                    ulong z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    z ^= z >> 31;
                    if (z < skip) continue;
                    value = z % bound;
                    return true;
                }
            }
            value = 0;
            return false;
        }
    }

    // One instance per encounter on the game thread. No inventory or save I/O.
    public sealed class GuardEncounter
    {
        private readonly uint seed, version;
        private readonly string encounter;
        private readonly CrystalQuality quality;
        private readonly AffixDef[] pool;
        public int Hits { get; private set; }
        public RollResult Crystal { get; private set; }
        public bool PickedUp { get; private set; }

        public GuardEncounter(uint seed, string encounter, CrystalQuality quality,
                              uint version, AffixDef[] pool)
        {
            this.seed = seed;
            this.encounter = encounter;
            this.quality = quality;
            this.version = version;
            this.pool = pool == null ? null : (AffixDef[])pool.Clone();
        }

        // Only the seventh valid hit signals a new crystal. Affix errors are diagnostic.
        public bool Hit()
        {
            if (Hits == 7) return false;
            Hits++;
            if (Hits < 7) return false;
            Crystal = CrystalRoll.Roll(seed, encounter, quality, version, pool);
            return true;
        }

        public bool TryPickUp()
        {
            if (Crystal == null || PickedUp) return false;
            PickedUp = true;
            return true;
        }
    }
}
