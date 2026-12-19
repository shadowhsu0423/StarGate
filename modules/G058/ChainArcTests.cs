using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G058
{
    public static class ChainArcTests
    {
        private static int failures;

        private static void Check(bool cond, string name)
        {
            if (!cond) { failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        private static bool SeqEq(IList<int> a, params int[] b)
        {
            if (a == null || a.Count != b.Length) return false;
            for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        public static int Main()
        {
            ArcTarget[] scene = new ArcTarget[]
            {
                new ArcTarget(1, 0, 0, 0, true), new ArcTarget(3, 0, 3, 4, true), new ArcTarget(2, 3, 4, 0, true),
                new ArcTarget(4, 3, 4, 5, true), new ArcTarget(5, 3, 4, 1, false), new ArcTarget(6, 100, 0, 0, true)
            };
            int[] ids; ChainArcError err;
            Check(ChainArc.TrySelect(scene, 1, new ChainArcConfig(2, 5.0), out ids, out err)
                && err == ChainArcError.None && SeqEq(ids, 1, 2, 4), "normal_tie_3d_alive_range");
            Check(ChainArc.TrySelect(scene, 1, new ChainArcConfig(0, 5.0), out ids, out err)
                && SeqEq(ids, 1), "boundary_zero_chains");
            Check(ChainArc.TrySelect(scene, 1, new ChainArcConfig(int.MaxValue, 5.0), out ids, out err)
                && SeqEq(ids, 1, 2, 4, 3), "boundary_max_int_chains");
            ArcTarget[] dups = new ArcTarget[]
            {
                new ArcTarget(1, 0, 0, 0, true), new ArcTarget(1, 0, 0, 0, true),
                new ArcTarget(2, 0, 0, 0, true), new ArcTarget(2, 1, 0, 0, true)
            };
            Check(ChainArc.TrySelect(dups, 1, new ChainArcConfig(5, 0.0), out ids, out err)
                && SeqEq(ids, 1, 2), "duplicate_ids_and_zero_range");
            Check(!ChainArc.TrySelect(new ArcTarget[0], 1, new ChainArcConfig(1, 5.0), out ids, out err)
                && err == ChainArcError.StartNotFound && ids.Length == 0, "empty_candidates");
            List<int> buf = new List<int> { 99 };
            ArcTarget[] badNan = new ArcTarget[] { new ArcTarget(1, 0, 0, 0, true), new ArcTarget(2, double.NaN, 0, 0, true) };
            ArcTarget[] badHuge = new ArcTarget[] { new ArcTarget(1, 0, 0, 0, true), new ArcTarget(2, 1e200, 0, 0, true) };
            Check(!ChainArc.TrySelectInto(badNan, 1, new ChainArcConfig(2, 5.0), buf, out err)
                && err == ChainArcError.InvalidTarget && SeqEq(buf, 99), "nan_no_partial_write");
            Check(!ChainArc.TrySelectInto(badHuge, 1, new ChainArcConfig(2, 5.0), buf, out err)
                && err == ChainArcError.InvalidTarget && SeqEq(buf, 99), "overflow_coord_no_partial_write");
            Check(!ChainArc.TrySelectInto(scene, 1, new ChainArcConfig(-1, 5.0), buf, out err)
                && err == ChainArcError.InvalidConfig && SeqEq(buf, 99), "neg_chains_no_partial_write");
            Check(!ChainArc.TrySelectInto(scene, 1, new ChainArcConfig(1, 1e200), buf, out err)
                && err == ChainArcError.InvalidConfig && SeqEq(buf, 99), "overflow_range_no_partial_write");
            Check(!ChainArc.TrySelectInto(null, 1, new ChainArcConfig(1, 5.0), buf, out err)
                && err == ChainArcError.NullInput && SeqEq(buf, 99), "null_input_no_partial_write");
            Check(ChainArc.TrySelectInto(scene, 1, new ChainArcConfig(2, 5.0), buf, out err)
                && err == ChainArcError.None && SeqEq(buf, 1, 2, 4), "error_recovery");
            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
