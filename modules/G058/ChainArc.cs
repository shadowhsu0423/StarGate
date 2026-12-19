using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G058
{
    public enum ChainArcError { None = 0, NullInput = 1, InvalidConfig = 2, InvalidTarget = 3, StartNotFound = 4 }

    public struct ArcTarget
    {
        public readonly int Id;
        public readonly double X, Y, Z;
        public readonly bool IsAlive;

        public ArcTarget(int id, double x, double y, double z, bool isAlive) { Id = id; X = x; Y = y; Z = z; IsAlive = isAlive; }
    }

    public struct ChainArcConfig
    {
        public readonly int MaxChains;
        public readonly double MaxJumpRange;

        public ChainArcConfig(int maxChains, double maxJumpRange) { MaxChains = maxChains; MaxJumpRange = maxJumpRange; }
    }

    public static class ChainArc
    {
        public const double MaxSafeValue = 1e100;

        public static bool TrySelect(
            IList<ArcTarget> candidates, int startTargetId, ChainArcConfig config,
            out int[] selectedIds, out ChainArcError error)
        {
            List<int> list = new List<int>();
            if (!TrySelectInto(candidates, startTargetId, config, list, out error))
            {
                selectedIds = new int[0];
                return false;
            }
            selectedIds = list.ToArray();
            return true;
        }

        public static bool TrySelectInto(
            IList<ArcTarget> candidates, int startTargetId, ChainArcConfig config,
            List<int> output, out ChainArcError error)
        {
            if (candidates == null || output == null) { error = ChainArcError.NullInput; return false; }
            if (config.MaxChains < 0 || !IsSafe(config.MaxJumpRange) || config.MaxJumpRange < 0.0)
            {
                error = ChainArcError.InvalidConfig;
                return false;
            }
            Dictionary<int, ArcTarget> unique = new Dictionary<int, ArcTarget>();
            for (int i = 0; i < candidates.Count; i++)
            {
                ArcTarget t = candidates[i];
                if (!IsSafe(t.X) || !IsSafe(t.Y) || !IsSafe(t.Z)) { error = ChainArcError.InvalidTarget; return false; }
                if (!unique.ContainsKey(t.Id)) unique.Add(t.Id, t);
            }
            ArcTarget current;
            if (!unique.TryGetValue(startTargetId, out current) || !current.IsAlive)
            {
                error = ChainArcError.StartNotFound;
                return false;
            }
            List<int> buffer = new List<int>();
            HashSet<int> visited = new HashSet<int>();
            buffer.Add(current.Id);
            visited.Add(current.Id);
            double maxRangeSq = config.MaxJumpRange * config.MaxJumpRange;
            for (int jumps = 0; jumps < config.MaxChains; jumps++)
            {
                bool found = false;
                ArcTarget best = default(ArcTarget);
                double bestDistSq = 0.0;
                foreach (ArcTarget t in unique.Values)
                {
                    if (!t.IsAlive || visited.Contains(t.Id)) continue;
                    double d2 = DistSq(current, t);
                    if (d2 <= maxRangeSq && (!found || d2 < bestDistSq || (d2 == bestDistSq && t.Id < best.Id)))
                    {
                        found = true; best = t; bestDistSq = d2;
                    }
                }
                if (!found) break;
                buffer.Add(best.Id);
                visited.Add(best.Id);
                current = best;
            }
            output.Clear();
            for (int i = 0; i < buffer.Count; i++) output.Add(buffer[i]);
            error = ChainArcError.None;
            return true;
        }

        private static bool IsSafe(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v) && Math.Abs(v) <= MaxSafeValue;
        }

        private static double DistSq(ArcTarget a, ArcTarget b)
        {
            double dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
            return dx * dx + dy * dy + dz * dz;
        }
    }
}
