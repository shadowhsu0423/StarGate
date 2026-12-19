using System;

namespace StarGate.Proposals.G068
{
    public static class PowerGridTests
    {
        private static void Check(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException(msg);
        }

        public static int Main()
        {
            try
            {
                bool threw = false;
                try { new PowerGrid(-1); } catch (ArgumentOutOfRangeException) { threw = true; }
                Check(threw, "negative threshold");
                var grid = new PowerGrid(10);
                PowerSnapshot snap;
                string err;
                var nodes = new PowerConsumer[]
                {
                    new PowerConsumer("node.low", 2, 60, true),
                    new PowerConsumer("node.high", 0, 50, true),
                    new PowerConsumer("node.off", 0, 90, false),
                    new PowerConsumer("node.mid", 1, 40, true)
                };
                Check(grid.TryEvaluate(70, nodes, out snap, out err), "priority case");
                Check(snap.Revision == 1 && snap.TotalDemand == 150 && snap.TotalAllocated == 70 && snap.RemainingSupply == 0, "totals");
                Check(snap.Allocations[0].Id == "node.high" && snap.Allocations[0].State == NodePowerState.Powered && snap.Allocations[0].Allocated == 50, "high");
                Check(snap.Allocations[1].Id == "node.off" && snap.Allocations[1].State == NodePowerState.Disconnected && snap.Allocations[1].Deficit == 90, "off");
                Check(snap.Allocations[2].Id == "node.mid" && snap.Allocations[2].State == NodePowerState.Shortage && snap.Allocations[2].Allocated == 20 && snap.Allocations[2].Deficit == 20, "mid");
                Check(snap.Allocations[3].Id == "node.low" && snap.Allocations[3].State == NodePowerState.Shortage && snap.Allocations[3].Allocated == 0, "low");
                Check(snap.AlertKeys.Contains("power.alert.disconnected") && snap.AlertKeys.Contains("power.alert.shortage"), "alerts");
                PowerSnapshot saved = grid.Current;
                Check(!grid.TryEvaluate(100, new[] { new PowerConsumer("node.dup", 0, 10, true), new PowerConsumer("node.dup", 1, 5, true) }, out snap, out err) && err == "power.err.duplicate_id", "dup");
                Check(!grid.TryEvaluate(100, new[] { new PowerConsumer("node.a", 0, long.MaxValue, true), new PowerConsumer("node.b", 1, 1, true) }, out snap, out err) && err == "power.err.overflow", "overflow");
                Check(!grid.TryEvaluate(-1, new PowerConsumer[0], out snap, out err) && err == "power.err.invalid_input", "neg supply");
                Check(!grid.TryEvaluate(10, null, out snap, out err) && err == "power.err.invalid_input", "null list");
                Check(!grid.TryEvaluate(10, new[] { new PowerConsumer("node.neg", 0, -5, true) }, out snap, out err) && err == "power.err.invalid_input", "neg demand");
                Check(object.ReferenceEquals(grid.Current, saved) && grid.Current.Revision == 1, "no partial write");
                Check(grid.TryEvaluate(55, new[] { new PowerConsumer("node.core", 0, 50, true) }, out snap, out err), "recover");
                Check(snap.Revision == 2 && snap.RemainingSupply == 5 && snap.AlertKeys.Contains("power.alert.low_reserve"), "low reserve");
                var zeroGrid = new PowerGrid(0);
                Check(zeroGrid.TryEvaluate(0, new[] { new PowerConsumer("node.idle", 0, 0, true) }, out snap, out err), "zero");
                Check(snap.Allocations[0].State == NodePowerState.Powered && snap.AlertKeys.Count == 0, "zero powered");
                Check(zeroGrid.TryEvaluate(0, new PowerConsumer[0], out snap, out err) && snap.Allocations.Count == 0, "empty");
                Console.WriteLine("PASS");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine("FAIL: " + ex.Message); return 1; }
        }
    }
}
