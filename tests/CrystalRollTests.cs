using System;
using System.Collections.Generic;

namespace StarGate.Business.Loot
{
    public static class CrystalRollTests
    {
        const CrystalQuality C = CrystalQuality.Common;
        const CrystalQuality R = CrystalQuality.Rare;
        const CrystalQuality E = CrystalQuality.Epic;
        const int H = Int32.MaxValue;

        static AffixDef[] Pool()
        {
            return new[] {
                new AffixDef("a", "D", H, C, -2, 2),
                new AffixDef("b", "D", H, C, 8, 8),
                new AffixDef("c", "U", H, C, Int32.MinValue, H),
                new AffixDef("d", "F", H, R, 1, 9),
                new AffixDef("e", "V", H, E, 0, 1)
            };
        }

        static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception(label);
        }

        static RollResult Draw(uint seed, CrystalQuality tier, AffixDef[] pool)
        {
            return CrystalRoll.Roll(seed, "echo", tier, 1, pool);
        }

        static void Error(string expected, RollResult r)
        {
            Check(!r.Ok && r.Error == expected && r.Affixes.Count == 0, expected);
        }

        static void Boundaries()
        {
            var p = Pool();
            Error("missing_pool", Draw(0, C, null));
            Error("invalid_encounter", CrystalRoll.Roll(1, " ", C, 1, p));
            Error("invalid_quality", Draw(0, (CrystalQuality)9, p));
            Error("invalid_affix", Draw(0, C, new AffixDef[] { null }));
            Error("duplicate_id", Draw(0, C, new[] { p[0], p[0] }));
            Error("invalid_weight", Draw(0, C, new[] { new AffixDef("x","g",-1,C,0,1) }));
            Error("invalid_range", Draw(0, C, new[] { p[0], new AffixDef("x","g",1,E,4,3) }));
            Error("invalid_tier", Draw(0, C, new[] { new AffixDef("x","g",1,(CrystalQuality)7,0,1) }));
            var empty = Draw(0, E, new AffixDef[0]);
            Check(empty.Ok && empty.PoolExhausted && empty.Affixes.Count == 0, "empty");
            var disabled = Draw(0, C, new[] { p[3], new AffixDef("x","g",0,C,0,0) });
            Check(disabled.Ok && disabled.PoolExhausted && disabled.Affixes.Count == 0, "filtered");
            var few = Draw(UInt32.MaxValue, E, new[] { p[0], p[1], p[2] });
            Check(few.Ok && few.PoolExhausted && few.Affixes.Count == 2 &&
                  few.Affixes[0].Group != few.Affixes[1].Group, "short pool");
            var v = Draw(2, E, p).Affixes;
            Check(v.Count == 3 && v[0].Id == "b" && v[0].Value == 8 &&
                  v[1].Id == "c" && v[1].Value == 685454129 &&
                  v[2].Id == "d" && v[2].Value == 4, "vector 2");
            v = Draw(5, E, p).Affixes;
            Check(v.Count == 3 && v[0].Id == "d" && v[0].Value == 3 &&
                  v[1].Id == "a" && v[1].Value == 2 &&
                  v[2].Id == "e" && v[2].Value == 1, "vector 5");
        }

        static void Lifecycle()
        {
            var p = Pool();
            var guard = new GuardEncounter(2, "echo", E, 1, p);
            p[0] = null;
            for (int i = 0; i < 6; i++)
                Check(!guard.Hit() && guard.Crystal == null && !guard.TryPickUp(), "early drop");
            Check(guard.Hit() && guard.Crystal.Ok, "seventh hit");
            var first = guard.Crystal;
            Check(!guard.Hit() && guard.Hits == 7 && first == guard.Crystal, "reroll");
            Check(guard.TryPickUp() && !guard.TryPickUp() && !guard.Hit(), "pickup");
            var bad = new GuardEncounter(0, "test", C, 1, p);
            for (int i = 0; i < 7; i++) bad.Hit();
            Error("invalid_affix", bad.Crystal);
            Check(bad.TryPickUp() && !bad.TryPickUp(), "base crystal");
        }

        static void Replay(uint seed)
        {
            var tier = (CrystalQuality)(seed % 3);
            var p = Pool();
            var a = Draw(seed, tier, p);
            var b = Draw(seed, tier, Pool());
            Check(a.Ok && b.Ok && !a.PoolExhausted && !b.PoolExhausted &&
                  a.Affixes.Count == (int)tier + 1 && b.Affixes.Count == a.Affixes.Count, "slots");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < a.Affixes.Count; i++)
            {
                var x = a.Affixes[i];
                var y = b.Affixes[i];
                Check(x.Id == y.Id && x.Group == y.Group && x.Value == y.Value, "replay");
                Check(ids.Add(x.Id) && groups.Add(x.Group), "mutex");
                var d = Array.Find(p, item => item.Id == x.Id);
                Check(d != null && d.Group == x.Group && (int)d.Tier <= (int)tier &&
                      x.Value >= d.Min && x.Value <= d.Max, "eligibility/range");
            }
        }

        public static int Main()
        {
            uint seed = 0;
            try
            {
                Boundaries();
                Lifecycle();
                for (; seed < 10000; seed++) Replay(seed);
                Console.WriteLine("PASS boundaries, lifecycle, 10000 seeds + 10000 replays");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL loop seed={0}: {1}", seed, ex);
                return 1;
            }
        }
    }
}
