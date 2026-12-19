using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G037
{
    public enum SupportStatus { Ok, NearLimit, Overloaded, Isolated }

    public struct BlockPos : IEquatable<BlockPos>
    {
        public readonly int X, Y, Z;
        public BlockPos(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(BlockPos o) { return X == o.X && Y == o.Y && Z == o.Z; }
        public override bool Equals(object obj) { return obj is BlockPos && Equals((BlockPos)obj); }
        public override int GetHashCode() { unchecked { return ((X * 397) ^ Y) * 397 ^ Z; } }
    }

    public sealed class SupportConfig
    {
        public int GroundY { get; private set; }
        public int MaxHorizontalReach { get; private set; }
        public int MaxLoadPerAnchor { get; private set; }
        public int WarnPercent { get; private set; }
        public SupportConfig(int groundY, int maxHorizontalReach, int maxLoadPerAnchor, int warnPercent)
        {
            if (maxHorizontalReach < 0 || maxLoadPerAnchor <= 0 || warnPercent < 1 || warnPercent > 100)
                throw new ArgumentOutOfRangeException("config");
            GroundY = groundY; MaxHorizontalReach = maxHorizontalReach;
            MaxLoadPerAnchor = maxLoadPerAnchor; WarnPercent = warnPercent;
        }
    }

    public struct SupportReport
    {
        public readonly SupportStatus Status;
        public readonly long TotalLoad, Capacity;
        public readonly int AnchorCount, IsolatedCount;
        public readonly string HintKey;
        public SupportReport(SupportStatus status, long totalLoad, long capacity, int anchors, int isolated, string hintKey)
        {
            Status = status; TotalLoad = totalLoad; Capacity = capacity;
            AnchorCount = anchors; IsolatedCount = isolated; HintKey = hintKey;
        }
    }

    public sealed class SupportHintTracker
    {
        private static readonly int[] Dx = { 1, -1, 0, 0, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 0, 0 };
        private static readonly int[] Dz = { 0, 0, 0, 0, 1, -1 };
        private readonly SupportConfig _cfg;
        private readonly Dictionary<BlockPos, int> _blocks = new Dictionary<BlockPos, int>();
        private long _totalLoad;

        public int BlockCount { get { return _blocks.Count; } }
        public SupportHintTracker(SupportConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _cfg = config;
        }

        public bool TryPlace(BlockPos pos, int weight, out string error)
        {
            return TryApplyBatch(new[] { pos }, new[] { weight }, out error);
        }

        public bool TryApplyBatch(BlockPos[] positions, int[] weights, out string error)
        {
            error = null;
            if (positions == null || weights == null || positions.Length != weights.Length) { error = "error.invalid_batch"; return false; }
            var seen = new HashSet<BlockPos>();
            long add = 0;
            for (int i = 0; i < positions.Length; i++)
            {
                if (weights[i] <= 0) { error = "error.invalid_weight"; return false; }
                if (_blocks.ContainsKey(positions[i]) || !seen.Add(positions[i])) { error = "error.duplicate_pos"; return false; }
                if (add > long.MaxValue - weights[i] || _totalLoad > long.MaxValue - (add + weights[i])) { error = "error.load_overflow"; return false; }
                add += weights[i];
            }
            for (int i = 0; i < positions.Length; i++) _blocks[positions[i]] = weights[i];
            _totalLoad += add;
            return true;
        }

        public bool TryRemove(BlockPos pos)
        {
            int w;
            if (!_blocks.TryGetValue(pos, out w)) return false;
            _blocks.Remove(pos);
            _totalLoad -= w;
            return true;
        }

        public SupportReport Evaluate()
        {
            if (_blocks.Count == 0) return new SupportReport(SupportStatus.Ok, 0, 0, 0, 0, GetHintKey(SupportStatus.Ok));
            var best = new Dictionary<BlockPos, int>();
            var queue = new Queue<BlockPos>();
            int anchors = 0;
            foreach (var kv in _blocks)
                if (kv.Key.Y <= _cfg.GroundY) { anchors++; best[kv.Key] = 0; queue.Enqueue(kv.Key); }
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                int steps = best[cur];
                for (int i = 0; i < 6; i++)
                {
                    if (!InRange(cur.X, Dx[i]) || !InRange(cur.Y, Dy[i]) || !InRange(cur.Z, Dz[i])) continue;
                    var next = new BlockPos(cur.X + Dx[i], cur.Y + Dy[i], cur.Z + Dz[i]);
                    if (!_blocks.ContainsKey(next)) continue;
                    int nextSteps = steps + (Dy[i] == 0 ? 1 : 0);
                    int prev;
                    if (nextSteps <= _cfg.MaxHorizontalReach && (!best.TryGetValue(next, out prev) || nextSteps < prev))
                    {
                        best[next] = nextSteps;
                        queue.Enqueue(next);
                    }
                }
            }
            int isolated = _blocks.Count - best.Count;
            long cap = (long)anchors * _cfg.MaxLoadPerAnchor;
            SupportStatus st = isolated > 0 ? SupportStatus.Isolated
                : (_totalLoad > cap ? SupportStatus.Overloaded
                : (IsNearLimit(_totalLoad, cap, _cfg.WarnPercent) ? SupportStatus.NearLimit : SupportStatus.Ok));
            return new SupportReport(st, _totalLoad, cap, anchors, isolated, GetHintKey(st));
        }

        private static bool InRange(int v, int d) { return !(d > 0 && v == int.MaxValue) && !(d < 0 && v == int.MinValue); }
        private static bool IsNearLimit(long load, long cap, int warn) { return cap > 0 && load >= (cap / 100L) * warn + ((cap % 100L) * warn + 99L) / 100L; }
        public static string GetHintKey(SupportStatus status)
        {
            return status == SupportStatus.Isolated ? "hint.support.isolated" : status == SupportStatus.Overloaded ? "hint.support.overloaded" : status == SupportStatus.NearLimit ? "hint.support.near_limit" : "hint.support.ok";
        }
    }
}
