using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G054
{
    public static class LootWeightTests
    {
        private static int _failures;

        private static void Check(bool cond, string name)
        {
            if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            const int Night = 1;
            const int SafeZone = 2;
            LootEntry[] pool = new LootEntry[]
            {
                new LootEntry("item.zero", 0L, 0, 0),
                new LootEntry("item.ore", 3L, 0, 0),
                new LootEntry("item.night_gem", 5L, Night, SafeZone),
                new LootEntry("item.day_herb", 2L, 0, Night)
            };

            List<string> r1 = new List<string>();
            List<string> r2 = new List<string>();
            ulong s1, s2, s3;
            LootStatus st;
            Check(LootRoller.TryRollBatch(pool, Night, 42UL, 24, r1, out s1, out st) && st == LootStatus.Ok, "normal_night");
            Check(LootRoller.TryRollBatch(pool, Night, 42UL, 24, r2, out s2, out st) && s1 == s2, "replay_seed");
            bool same = r1.Count == 24 && r2.Count == 24;
            bool validNight = true;
            for (int i = 0; i < r1.Count; i++)
            {
                if (r1[i] != r2[i]) same = false;
                if (r1[i] != "item.ore" && r1[i] != "item.night_gem") validNight = false;
            }
            Check(same, "replay_sequence");
            Check(validNight, "zero_and_condition_filter");

            string single;
            Check(LootRoller.TryRollSingle(pool, Night | SafeZone, 0UL, out single, out s3, out st) && single == "item.ore" && s3 != 0UL, "forbidden_and_zero_seed");
            LootEntry[] dupPool = new LootEntry[] { new LootEntry("item.ore", 2L, 0, 0), new LootEntry("item.ore", 3L, 0, 0) };
            List<string> dupOut = new List<string>();
            Check(LootRoller.TryRollBatch(dupPool, 0, 7UL, 5, dupOut, out s3, out st) && dupOut.Count == 5 && dupOut[0] == "item.ore", "duplicate_entries");

            List<string> guarded = new List<string> { "item.keep" };
            Check(LootRoller.TryRollBatch(pool, 0, 9UL, 0, guarded, out s3, out st) && st == LootStatus.Ok && guarded.Count == 1 && s3 == 9UL, "zero_count");
            LootEntry[] zeroOnly = new LootEntry[] { new LootEntry("item.zero", 0L, 0, 0) };
            Check(!LootRoller.TryRollBatch(zeroOnly, 0, 9UL, 2, guarded, out s3, out st) && st == LootStatus.EmptyEligiblePool && guarded.Count == 1, "empty_eligible");
            LootEntry[] overflowPool = new LootEntry[] { new LootEntry("item.a", long.MaxValue, 0, 0), new LootEntry("item.b", 1L, 0, 0) };
            Check(!LootRoller.TryRollBatch(overflowPool, 0, 9UL, 2, guarded, out s3, out st) && st == LootStatus.WeightOverflow && guarded.Count == 1 && s3 == 9UL, "overflow_no_write");
            LootEntry[] badPool = new LootEntry[] { new LootEntry("item.bad", -1L, 0, 0) };
            Check(!LootRoller.TryRollBatch(badPool, 0, 9UL, 1, guarded, out s3, out st) && st == LootStatus.InvalidPool && guarded.Count == 1, "negative_weight");
            Check(!LootRoller.TryRollBatch(pool, 0, 9UL, -1, guarded, out s3, out st) && st == LootStatus.InvalidCount && guarded.Count == 1, "negative_count");
            Check(!LootRoller.TryRollBatch(pool, 0, 9UL, 1, null, out s3, out st) && st == LootStatus.InvalidTarget, "null_target");
            Check(LootRoller.TryRollBatch(pool, 0, 9UL, 2, guarded, out s3, out st) && st == LootStatus.Ok && guarded.Count == 3 && guarded[0] == "item.keep", "error_recovery");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
