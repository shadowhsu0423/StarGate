using System;

namespace StarGate.Proposals.FrameStats
{
    public static class FrameStatsTests
    {
        private static int failures;

        public static int Main()
        {
            TestEmptyAndSmallSamples();
            TestRingOverwrite();
            TestDuplicatesAndBoundary();
            TestInvalidInputsDoNotMutate();
            TestPercentileDefinition();
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static void TestEmptyAndSmallSamples()
        {
            FrameStats s = new FrameStats(5, FrameStats.DefaultThresholdMs);
            FrameStatsSummary empty = s.GetSummary();
            Assert(empty.Count == 0 && empty.MaxMs == 0.0 && empty.OverThresholdRatio == 0.0, "empty");
            Assert(s.TryRecord(16.5), "record1");
            FrameStatsSummary one = s.GetSummary();
            Assert(one.Count == 1 && Near(one.P50Ms, 16.5) && Near(one.P99Ms, 16.5) && Near(one.MaxMs, 16.5), "one");
        }

        private static void TestRingOverwrite()
        {
            FrameStats s = new FrameStats(4, 22.0);
            s.TryRecord(30.0); s.TryRecord(30.0); s.TryRecord(10.0); s.TryRecord(10.0);
            s.TryRecord(12.0); s.TryRecord(14.0);
            FrameStatsSummary sum = s.GetSummary();
            Assert(sum.Count == 4 && Near(sum.P50Ms, 10.0) && Near(sum.MaxMs, 14.0) && Near(sum.OverThresholdRatio, 0.0), "ring");
        }

        private static void TestDuplicatesAndBoundary()
        {
            FrameStats s = new FrameStats(5, 22.0);
            for (int i = 0; i < 5; i++) { s.TryRecord(22.0); }
            FrameStatsSummary sum = s.GetSummary();
            Assert(Near(sum.P50Ms, 22.0) && Near(sum.P95Ms, 22.0) && Near(sum.P99Ms, 22.0) && Near(sum.OverThresholdRatio, 0.0), "dup");
        }

        private static void TestInvalidInputsDoNotMutate()
        {
            AssertThrows(delegate { new FrameStats(0, 22.0); }, "cap0");
            AssertThrows(delegate { new FrameStats(FrameStats.MaxCapacity + 1, 22.0); }, "capMax");
            AssertThrows(delegate { new FrameStats(4, -1.0); }, "negThresh");
            FrameStats s = new FrameStats(4, 22.0);
            s.TryRecord(10.0);
            Assert(!s.TryRecord(-0.1) && !s.TryRecord(double.NaN) && !s.TryRecord(double.PositiveInfinity), "invalid");
            FrameStatsSummary sum = s.GetSummary();
            Assert(s.Count == 1 && Near(sum.MaxMs, 10.0), "noMutate");
        }

        private static void TestPercentileDefinition()
        {
            FrameStats s = new FrameStats(100, 22.0);
            for (int i = 1; i <= 100; i++) { s.TryRecord((double)i); }
            FrameStatsSummary sum = s.GetSummary();
            Assert(Near(sum.P50Ms, 50.0) && Near(sum.P95Ms, 95.0) && Near(sum.P99Ms, 99.0) && Near(sum.MaxMs, 100.0) && Near(sum.OverThresholdRatio, 0.78), "pct");
        }

        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

        private static void Assert(bool cond, string name)
        {
            if (!cond) { failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        private static void AssertThrows(Action action, string name)
        {
            try { action(); failures++; Console.Error.WriteLine("NO THROW: " + name); }
            catch (ArgumentOutOfRangeException) { }
        }
    }
}
