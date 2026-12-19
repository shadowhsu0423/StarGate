using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G028
{
    public static class FaceMergeTests
    {
        private static int _failures;

        private static void Check(bool cond, string name)
        {
            if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); }
        }

        private static bool VerifyCoverage(int w, int h, int[] src, int emptyId, List<MergedQuad> quads)
        {
            int[] grid = new int[w * h];
            bool[] seen = new bool[w * h];
            for (int i = 0; i < grid.Length; i++) { grid[i] = emptyId; }
            for (int i = 0; i < quads.Count; i++)
            {
                MergedQuad q = quads[i];
                if (q.U < 0 || q.V < 0 || q.Width <= 0 || q.Height <= 0 || q.U + q.Width > w || q.V + q.Height > h || q.MaterialId == emptyId)
                { return false; }
                for (int dy = 0; dy < q.Height; dy++)
                {
                    for (int dx = 0; dx < q.Width; dx++)
                    {
                        int idx = (q.V + dy) * w + (q.U + dx);
                        if (seen[idx]) { return false; }
                        seen[idx] = true;
                        grid[idx] = q.MaterialId;
                    }
                }
            }
            for (int i = 0; i < src.Length; i++) { if (grid[i] != src[i]) { return false; } }
            return true;
        }

        public static int Main()
        {
            FaceMergeOptions opt = FaceMergeOptions.Default;
            List<MergedQuad> quads = new List<MergedQuad>();
            string err;

            Check(FaceMerger.TryMergeSlice(1, 1, new[] { 0 }, opt, quads, out err) && quads.Count == 0, "1x1 empty");
            Check(FaceMerger.TryMergeSlice(1, 1, new[] { 7 }, opt, quads, out err) && quads.Count == 1 && quads[0].Equals(new MergedQuad(0, 0, 1, 1, 7)), "1x1 solid");

            int[] ring = { 1, 1, 1, 1, 0, 1, 1, 1, 1 };
            Check(FaceMerger.TryMergeSlice(3, 3, ring, opt, quads, out err) && quads.Count == 4 && VerifyCoverage(3, 3, ring, 0, quads), "3x3 ring hole");

            List<MergedQuad> repeat = new List<MergedQuad>();
            Check(FaceMerger.TryMergeSlice(3, 3, ring, opt, repeat, out err) && repeat.Count == quads.Count, "repeat count");
            bool same = repeat.Count == quads.Count;
            for (int i = 0; same && i < quads.Count; i++) { same = quads[i].Equals(repeat[i]); }
            Check(same, "repeat deterministic");

            int[] multi = { 1, 1, 2, 2, 1, 0, 2, 2, 1, 1, 1, 0 };
            Check(FaceMerger.TryMergeSlice(4, 3, multi, opt, quads, out err) && quads.Count == 4 && VerifyCoverage(4, 3, multi, 0, quads), "multi-material hole");

            int[] chunk = new int[32 * 32];
            for (int i = 0; i < chunk.Length; i++) { chunk[i] = 5; }
            chunk[15 * 32 + 15] = 0; chunk[15 * 32 + 16] = 0; chunk[16 * 32 + 15] = 0; chunk[16 * 32 + 16] = 0;
            Check(FaceMerger.TryMergeSlice(32, 32, chunk, opt, quads, out err) && quads.Count == 4 && VerifyCoverage(32, 32, chunk, 0, quads), "32x32 hole");

            MergedQuad sentinel = new MergedQuad(0, 0, 1, 1, 9);
            quads.Clear(); quads.Add(sentinel);
            Check(!FaceMerger.TryMergeSlice(0, 4, new int[0], opt, quads, out err) && quads.Count == 1 && quads[0].Equals(sentinel), "zero dim no partial");
            Check(!FaceMerger.TryMergeSlice(33, 32, new int[1], opt, quads, out err) && quads.Count == 1 && quads[0].Equals(sentinel), "over max dim");
            Check(!FaceMerger.TryMergeSlice(int.MaxValue, 2, new int[1], new FaceMergeOptions(int.MaxValue, 0), quads, out err) && quads.Count == 1 && quads[0].Equals(sentinel), "overflow guard");
            Check(!FaceMerger.TryMergeSlice(2, 2, null, opt, quads, out err) && !FaceMerger.TryMergeSlice(2, 2, new int[3], opt, quads, out err) && quads.Count == 1 && quads[0].Equals(sentinel), "null or mismatch");
            Check(!FaceMerger.TryMergeSlice(1, 1, new[] { 1 }, null, quads, out err) && !FaceMerger.TryMergeSlice(1, 1, new[] { 1 }, opt, null, out err) && quads.Count == 1 && quads[0].Equals(sentinel), "null opt or out");
            Check(FaceMerger.TryMergeSlice(2, 2, new[] { 4, 4, 4, 4 }, opt, quads, out err) && quads.Count == 1 && quads[0].Equals(new MergedQuad(0, 0, 2, 2, 4)), "error recovery");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
