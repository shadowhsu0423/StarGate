using System;

namespace StarGate.Proposals.G075
{
    public static class SupplyRouteTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            string err;
            var net = new SupplyRouteNetwork(new RouteConfig(1000, 2));
            RouteEdge[] init = new RouteEdge[]
            {
                new RouteEdge("edge.b1", "node.hub", "node.mid", 10, true, false),
                new RouteEdge("edge.r1", "node.mid", "node.out", 10, false, false),
                new RouteEdge("edge.b2", "node.hub", "node.det", 20, true, false),
                new RouteEdge("edge.r2", "node.det", "node.out", 20, false, false)
            };
            Check(net.TryUpsertEdges(init, out err) && net.EdgeCount == 4, "init_upsert");
            Check(net.TryUpsertEdges(init, out err) && net.EdgeCount == 4, "duplicate_upsert");
            RouteResult r1 = net.PlanRoute("node.hub", "node.out", null);
            Check(r1.Status == RouteStatus.Ok && r1.TotalCost == 22 && r1.Path.Length == 3, "normal_route");
            Check(net.TrySetBridgeBroken("edge.b1", true, out err), "break_b1");
            Check(net.TrySetBridgeBroken("edge.b1", true, out err), "duplicate_break_b1");
            RouteResult r2 = net.PlanRoute("node.hub", "node.out", r1.Path);
            Check(r2.Status == RouteStatus.Rerouted && r2.TotalCost == 42 && r2.Path[1] == "node.det", "reroute");
            Check(net.TrySetBridgeBroken("edge.b2", true, out err), "break_b2");
            RouteResult r3 = net.PlanRoute("node.hub", "node.out", r2.Path);
            Check(r3.Status == RouteStatus.NoPath && r3.Path.Length == 0, "no_path");
            Check(net.TrySetBridgeBroken("edge.b1", false, out err), "repair_b1");
            RouteResult r4 = net.PlanRoute("node.hub", "node.out", r2.Path);
            Check(r4.Status == RouteStatus.Rerouted && r4.TotalCost == 22 && r4.Path[1] == "node.mid", "recover_route");
            Check(!net.TrySetBridgeBroken("edge.r1", true, out err) && err == "not_bridge", "reject_non_bridge");
            Check(!net.TryUpsertEdges(new RouteEdge[] { new RouteEdge("edge.ok", "node.a", "node.b", 5, false, false), new RouteEdge("edge.bad", "node.a", "node.a", 5, false, false) }, out err) && net.EdgeCount == 4, "atomic_batch");
            Check(net.PlanRoute("node.hub", "node.hub", null).TotalCost == 0 && net.PlanRoute("", "node.out", null).Status == RouteStatus.Invalid, "boundaries");
            var big = new SupplyRouteNetwork(new RouteConfig(int.MaxValue, 0));
            Check(big.TryUpsertEdges(new RouteEdge[] { new RouteEdge("edge.h1", "node.a", "node.b", 1500000000, false, false), new RouteEdge("edge.h2", "node.b", "node.c", 1500000000, false, false) }, out err) && big.PlanRoute("node.a", "node.c", null).Status == RouteStatus.NoPath, "no_overflow");
            Console.WriteLine(_failed == 0 ? "PASS" : "FAILED: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
