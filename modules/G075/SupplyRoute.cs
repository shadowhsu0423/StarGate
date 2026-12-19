using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G075
{
    public enum RouteStatus { Ok, Rerouted, NoPath, Invalid }

    public sealed class RouteConfig
    {
        public readonly int MaxCost, BridgePenalty;
        public RouteConfig(int maxCost, int bridgePenalty)
        {
            if (maxCost <= 0) throw new ArgumentOutOfRangeException("maxCost");
            if (bridgePenalty < 0 || bridgePenalty > maxCost) throw new ArgumentOutOfRangeException("bridgePenalty");
            MaxCost = maxCost; BridgePenalty = bridgePenalty;
        }
    }

    public sealed class RouteEdge
    {
        public readonly string Id, From, To;
        public readonly int Cost;
        public readonly bool IsBridge, IsBroken;
        public RouteEdge(string id, string from, string to, int cost, bool isBridge, bool isBroken) { Id = id; From = from; To = to; Cost = cost; IsBridge = isBridge; IsBroken = isBroken; }
    }

    public sealed class RouteResult
    {
        public readonly RouteStatus Status;
        public readonly string[] Path;
        public readonly int TotalCost;
        public readonly string Message;
        public RouteResult(RouteStatus status, string[] path, int totalCost, string message) { Status = status; Path = path ?? new string[0]; TotalCost = totalCost; Message = message ?? string.Empty; }
    }

    public sealed class SupplyRouteNetwork
    {
        private readonly RouteConfig _config;
        private readonly Dictionary<string, RouteEdge> _edges = new Dictionary<string, RouteEdge>(StringComparer.Ordinal);
        public SupplyRouteNetwork(RouteConfig config) { if (config == null) throw new ArgumentNullException("config"); _config = config; }
        public int EdgeCount { get { return _edges.Count; } }

        public bool TryUpsertEdges(IList<RouteEdge> batch, out string error)
        {
            error = string.Empty;
            if (batch == null || batch.Count == 0) { error = "empty_batch"; return false; }
            var staged = new Dictionary<string, RouteEdge>(StringComparer.Ordinal);
            for (int i = 0; i < batch.Count; i++)
            {
                RouteEdge e = batch[i];
                if (e == null || string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.From) || string.IsNullOrWhiteSpace(e.To)) { error = "invalid_fields"; return false; }
                if (string.Equals(e.From, e.To, StringComparison.Ordinal)) { error = "self_loop"; return false; }
                long eff = (long)e.Cost + (e.IsBridge ? _config.BridgePenalty : 0L);
                if (e.Cost <= 0 || eff > _config.MaxCost) { error = "cost_range"; return false; }
                staged[e.Id] = e;
            }
            foreach (KeyValuePair<string, RouteEdge> kv in staged) _edges[kv.Key] = kv.Value;
            return true;
        }

        public bool TrySetBridgeBroken(string edgeId, bool broken, out string error)
        {
            error = string.Empty;
            RouteEdge cur;
            if (string.IsNullOrWhiteSpace(edgeId) || !_edges.TryGetValue(edgeId, out cur)) { error = "not_found"; return false; }
            if (!cur.IsBridge) { error = "not_bridge"; return false; }
            if (cur.IsBroken == broken) return true;
            _edges[edgeId] = new RouteEdge(cur.Id, cur.From, cur.To, cur.Cost, true, broken);
            return true;
        }

        public RouteResult PlanRoute(string start, string goal, string[] previousPath)
        {
            if (string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(goal)) return new RouteResult(RouteStatus.Invalid, null, 0, "invalid_endpoints");
            if (string.Equals(start, goal, StringComparison.Ordinal)) return new RouteResult(RouteStatus.Ok, new string[] { start }, 0, "same_node");
            var adj = new Dictionary<string, List<RouteEdge>>(StringComparer.Ordinal);
            foreach (RouteEdge e in _edges.Values)
            {
                if (e.IsBroken) continue;
                List<RouteEdge> list;
                if (!adj.TryGetValue(e.From, out list)) { list = new List<RouteEdge>(); adj[e.From] = list; }
                list.Add(e);
            }
            var dist = new Dictionary<string, int>(StringComparer.Ordinal);
            var prev = new Dictionary<string, string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            dist[start] = 0;
            while (true)
            {
                string best = null; int bestDist = int.MaxValue;
                foreach (KeyValuePair<string, int> kv in dist)
                {
                    if (visited.Contains(kv.Key)) continue;
                    if (best == null || kv.Value < bestDist || (kv.Value == bestDist && string.CompareOrdinal(kv.Key, best) < 0)) { bestDist = kv.Value; best = kv.Key; }
                }
                if (best == null || string.Equals(best, goal, StringComparison.Ordinal)) break;
                visited.Add(best);
                List<RouteEdge> nextEdges;
                if (!adj.TryGetValue(best, out nextEdges)) continue;
                for (int i = 0; i < nextEdges.Count; i++)
                {
                    RouteEdge e = nextEdges[i];
                    long cand = (long)bestDist + e.Cost + (e.IsBridge ? _config.BridgePenalty : 0L);
                    if (cand > _config.MaxCost) continue;
                    int curDist;
                    if (!dist.TryGetValue(e.To, out curDist) || (int)cand < curDist) { dist[e.To] = (int)cand; prev[e.To] = best; }
                }
            }
            int goalDist;
            if (!dist.TryGetValue(goal, out goalDist)) return new RouteResult(RouteStatus.NoPath, null, 0, "unreachable");
            var rev = new List<string>();
            for (string n = goal; n != null; ) { rev.Add(n); string p; n = prev.TryGetValue(n, out p) ? p : null; }
            rev.Reverse();
            string[] path = rev.ToArray();
            bool rerouted = previousPath != null && previousPath.Length > 0 && !PathsEqual(previousPath, path);
            return new RouteResult(rerouted ? RouteStatus.Rerouted : RouteStatus.Ok, path, goalDist, rerouted ? "rerouted" : "ok");
        }

        private static bool PathsEqual(string[] a, string[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
            return true;
        }
    }
}
