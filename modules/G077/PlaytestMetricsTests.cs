using System;
using System.Reflection;

namespace StarGate.Proposals.G077
{
    public static class PlaytestMetricsTests
    {
        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException(msg);
        }
        private static void AssertBadConfig(MetricsConfig cfg)
        {
            bool threw = false;
            try { new PlaytestMetricsMachine(cfg); } catch (ArgumentException) { threw = true; }
            Assert(threw, "Expected ArgumentException.");
        }
        private static void CheckAbort(PlaytestMetricsMachine m, int chunks, int secs, bool explicitComplete)
        {
            m.Reset();
            Assert(m.StartSession() == MetricError.None, "restart");
            Assert(m.RecordEvent(1, MetricEventKind.ChunkVisited, chunks, secs) == MetricError.None, "abort rec");
            Assert(m.FinishSession(2, 0, explicitComplete) == MetricError.None, "abort fin");
            Assert(m.GetSnapshot().Outcome == SessionOutcome.AbortedEarly, "expected AbortedEarly");
        }
        public static int Main()
        {
            AssertBadConfig(null); AssertBadConfig(new MetricsConfig(0, 1, 600, 10));
            AssertBadConfig(new MetricsConfig(300, -1, 600, 10)); AssertBadConfig(new MetricsConfig(300, 1, 200, 10));
            AssertBadConfig(new MetricsConfig(300, 1, 600, 0));
            PlaytestMetricsMachine m = new PlaytestMetricsMachine(new MetricsConfig(300, 2, 1000, 7));
            Assert(m.RecordEvent(1, MetricEventKind.ChunkVisited, 1, 10) == MetricError.InvalidState, "idle rec");
            Assert(m.FinishSession(1, 0, true) == MetricError.InvalidState, "idle fin");
            Assert(m.StartSession() == MetricError.None, "start");
            Assert(m.StartSession() == MetricError.InvalidState, "double start");
            Assert(m.RecordEvent(1, MetricEventKind.ChunkVisited, 2, 120) == MetricError.None, "chunks");
            Assert(m.RecordEvent(2, MetricEventKind.CameraSwitched, 3, 30) == MetricError.None, "camera");
            Assert(m.RecordEvent(3, MetricEventKind.BatchCrafted, 4, 50) == MetricError.None, "craft");
            Assert(m.RecordEvent(4, MetricEventKind.PlayerDied, 1, 20) == MetricError.None, "death");
            Assert(m.RecordEvent(5, MetricEventKind.BackpackRecovered, 1, 40) == MetricError.None, "recover");
            Assert(m.RecordEvent(6, MetricEventKind.ItemBroken, int.MaxValue, 40) == MetricError.None, "broken");
            Assert(m.RecordEvent(6, MetricEventKind.ItemBroken, 1, 1) == MetricError.DuplicateEvent, "dup");
            Assert(m.RecordEvent(1, MetricEventKind.ChunkVisited, 1, 1) == MetricError.DuplicateEvent, "dup old");
            Assert(m.RecordEvent(0, MetricEventKind.ChunkVisited, 1, 1) == MetricError.InvalidInput, "bad id");
            Assert(m.RecordEvent(7, MetricEventKind.ChunkVisited, 0, 1) == MetricError.InvalidInput, "bad amt");
            Assert(m.RecordEvent(7, MetricEventKind.ChunkVisited, 1, -1) == MetricError.InvalidInput, "bad dt");
            Assert(m.RecordEvent(7, (MetricEventKind)99, 1, 1) == MetricError.InvalidInput, "bad kind");
            Assert(m.RecordEvent(7, MetricEventKind.ItemBroken, 1, 10) == MetricError.Overflow, "cnt ovf");
            Assert(m.RecordEvent(7, MetricEventKind.BatchCrafted, 1, 701) == MetricError.Overflow, "time ovf");
            PlaytestSnapshot mid = m.GetSnapshot();
            Assert(mid.ElapsedSeconds == 300 && mid.EventCount == 6 && mid.BatchCrafts == 4 && mid.ItemsBroken == int.MaxValue, "atomic");
            Assert(m.RecordEvent(7, MetricEventKind.BatchCrafted, 1, 0) == MetricError.None, "recover");
            Assert(m.RecordEvent(8, MetricEventKind.BatchCrafted, 1, 0) == MetricError.CapacityReached, "cap");
            Assert(m.FinishSession(9, 701, true) == MetricError.Overflow, "fin ovf");
            Assert(m.GetSnapshot().Phase == SessionPhase.Active, "still active");
            Assert(m.FinishSession(9, 0, true) == MetricError.None, "fin ok");
            PlaytestSnapshot done = m.GetSnapshot();
            Assert(done.Phase == SessionPhase.Closed && done.Outcome == SessionOutcome.CompletedObservation, "done");
            Assert(done.ChunkVisits == 2 && done.CameraSwitches == 3 && done.BatchCrafts == 5 && done.Deaths == 1 && done.BackpackRecoveries == 1, "sum");
            Assert(m.RecordEvent(10, MetricEventKind.ChunkVisited, 1, 1) == MetricError.InvalidState, "closed rec");
            Assert(m.FinishSession(10, 0, true) == MetricError.InvalidState, "closed fin");
            CheckAbort(m, 2, 300, false); CheckAbort(m, 2, 299, true); CheckAbort(m, 1, 300, true);
            foreach (PropertyInfo p in typeof(PlaytestSnapshot).GetProperties()) Assert(p.PropertyType != typeof(string), "no pii");
            Console.WriteLine("G077 PASS"); return 0;
        }
    }
}
