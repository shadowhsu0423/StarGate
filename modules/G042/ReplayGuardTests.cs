using System;

namespace StarGate.Proposals.G042
{
    public static class ReplayGuardTests
    {
        private static int _failures;

        public static int Main()
        {
            TestConfigValidation();
            TestNormalDuplicateConflict();
            TestErrorRecoveryAndNoPartialWrite();
            TestWindowExpiryCapacityAndOverflow();
            Console.WriteLine(_failures == 0 ? "PASS: G042 ReplayGuardTests" : "FAIL: " + _failures);
            return _failures == 0 ? 0 : 1;
        }

        private static void Assert(bool ok, string name) { if (!ok) { _failures++; Console.Error.WriteLine("FAIL: " + name); } }

        private static void AssertThrows<T>(Action action, string name) where T : Exception
        {
            try { action(); _failures++; Console.Error.WriteLine("FAIL: " + name); } catch (T) { }
        }

        private static void TestConfigValidation()
        {
            AssertThrows<ArgumentOutOfRangeException>(() => new ReplayGuardConfig(0, 10), "maxEntries=0");
            AssertThrows<ArgumentOutOfRangeException>(() => new ReplayGuardConfig(2, -1), "window=-1");
            AssertThrows<ArgumentException>(() => new ReplayGuard(new ReplayGuardConfig()), "defaultConfig");
        }

        private static void TestNormalDuplicateConflict()
        {
            ReplayGuard g = new ReplayGuard(new ReplayGuardConfig(2, 10));
            ulong fpA = ReplayGuard.ComputeFingerprint("craft:item.ore:5");
            ulong fpB = ReplayGuard.ComputeFingerprint("craft:item.ore:9");
            ReplayResult r1 = g.Evaluate("cmd-1", fpA, 100);
            ReplayResult r2 = g.Evaluate("cmd-1", fpA, 105);
            ReplayResult r3 = g.Evaluate("cmd-1", fpB, 106);
            Assert(r1.Decision == ReplayDecision.Accepted && r1.CachedCount == 1, "accept");
            Assert(r2.Decision == ReplayDecision.Duplicate && r2.StoredFingerprint == fpA, "duplicate");
            Assert(r3.Decision == ReplayDecision.Conflict && r3.StoredFingerprint == fpA && g.Count == 1, "conflictNoOverwrite");
        }

        private static void TestErrorRecoveryAndNoPartialWrite()
        {
            ReplayGuard g = new ReplayGuard(new ReplayGuardConfig(2, 10));
            ulong fp = ReplayGuard.ComputeFingerprint("move:0,1,0");
            g.Evaluate("cmd-1", fp, 50);
            Assert(g.Evaluate(null, fp, 51).Decision == ReplayDecision.InvalidInput && g.LastTick == 50, "nullId");
            Assert(g.Evaluate("", fp, 51).Decision == ReplayDecision.InvalidInput && g.Count == 1, "emptyId");
            Assert(g.Evaluate("cmd-2", fp, -1).Decision == ReplayDecision.InvalidInput && g.LastTick == 50, "negTick");
            Assert(g.Evaluate("cmd-2", fp, 49).Decision == ReplayDecision.InvalidInput && g.Count == 1, "backTick");
            Assert(g.Evaluate("cmd-2", fp, 52).Decision == ReplayDecision.Accepted && g.Count == 2, "recoverAfterInvalid");
            g.Reset();
            Assert(g.Count == 0 && g.Evaluate("cmd-1", fp, 0).Decision == ReplayDecision.Accepted, "reset");
        }

        private static void TestWindowExpiryCapacityAndOverflow()
        {
            ReplayGuard g = new ReplayGuard(new ReplayGuardConfig(2, 10));
            ulong fp = ReplayGuard.ComputeFingerprint("drop:bag");
            g.Evaluate("a", fp, 0);
            g.Evaluate("b", fp, 5);
            g.Evaluate("c", fp, 6);
            Assert(g.Count == 2 && g.Evaluate("a", fp, 6).Decision == ReplayDecision.Accepted, "capacityEvict");
            Assert(g.Evaluate("a", fp, long.MaxValue).Decision == ReplayDecision.Accepted && g.Count == 1, "expiryMaxTick");
            ReplayGuard noTtl = new ReplayGuard(new ReplayGuardConfig(2, 0));
            noTtl.Evaluate("x", fp, 0);
            Assert(noTtl.Evaluate("x", fp, long.MaxValue).Decision == ReplayDecision.Duplicate, "noTtlMaxTick");
        }
    }
}
