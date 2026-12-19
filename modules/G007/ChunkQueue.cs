using System;
using System.Collections.Generic;

namespace StarGate.Proposals.ChunkQueue
{
    public struct ChunkCoord : IEquatable<ChunkCoord>
    {
        public const int ChunkSize = 32;
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public ChunkCoord(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(ChunkCoord other) { return X == other.X && Y == other.Y && Z == other.Z; }
        public override bool Equals(object obj) { return obj is ChunkCoord && Equals((ChunkCoord)obj); }
        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + X;
                h = h * 31 + Y;
                return h * 31 + Z;
            }
        }
    }

    public sealed class ChunkQueueConfig
    {
        public int MaxPerFrame = 4;
        public int MaxPending = 1024;
        public double DistanceWeight = 1.0;
        public double WaitAgeWeight = 2.0;
        public double MaxDistanceClamp = 10000.0;

        public ChunkQueueConfig CloneValidated()
        {
            if (MaxPerFrame < 1 || MaxPending < 1) throw new ArgumentOutOfRangeException("MaxPerFrame");
            if (double.IsNaN(DistanceWeight) || double.IsInfinity(DistanceWeight) || DistanceWeight < 0.0) throw new ArgumentOutOfRangeException("DistanceWeight");
            if (double.IsNaN(WaitAgeWeight) || double.IsInfinity(WaitAgeWeight) || WaitAgeWeight < 0.0) throw new ArgumentOutOfRangeException("WaitAgeWeight");
            if (double.IsNaN(MaxDistanceClamp) || double.IsInfinity(MaxDistanceClamp) || MaxDistanceClamp <= 0.0) throw new ArgumentOutOfRangeException("MaxDistanceClamp");
            return new ChunkQueueConfig { MaxPerFrame = MaxPerFrame, MaxPending = MaxPending, DistanceWeight = DistanceWeight, WaitAgeWeight = WaitAgeWeight, MaxDistanceClamp = MaxDistanceClamp };
        }
    }

    public struct RebuildJob
    {
        public readonly ChunkCoord Coord;
        public readonly long Revision;
        public readonly double Score;
        public RebuildJob(ChunkCoord coord, long revision, double score) { Coord = coord; Revision = revision; Score = score; }
    }

    public sealed class ChunkRebuildQueue
    {
        private sealed class Entry { public ChunkCoord Coord; public long Revision; public long EnqueueTick; }
        private readonly ChunkQueueConfig config;
        private readonly Dictionary<ChunkCoord, Entry> pending = new Dictionary<ChunkCoord, Entry>();
        private readonly Dictionary<ChunkCoord, long> latestRevisions = new Dictionary<ChunkCoord, long>();
        private long currentTick;

        public ChunkRebuildQueue(ChunkQueueConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            this.config = config.CloneValidated();
        }

        public int PendingCount { get { return pending.Count; } }
        public long CurrentTick { get { return currentTick; } }

        public bool Enqueue(ChunkCoord coord, out long revision)
        {
            Entry existing;
            if (pending.TryGetValue(coord, out existing))
            {
                revision = existing.Revision + 1;
                existing.Revision = revision;
                latestRevisions[coord] = revision;
                return true;
            }
            if (pending.Count >= config.MaxPending) { revision = 0; return false; }
            long prev;
            latestRevisions.TryGetValue(coord, out prev);
            revision = prev + 1;
            latestRevisions[coord] = revision;
            pending[coord] = new Entry { Coord = coord, Revision = revision, EnqueueTick = currentTick };
            return true;
        }

        public bool CancelUnload(ChunkCoord coord)
        {
            bool a = pending.Remove(coord);
            bool b = latestRevisions.Remove(coord);
            return a || b;
        }

        public List<RebuildJob> DequeueFrame(ChunkCoord focus)
        {
            var list = new List<RebuildJob>(pending.Count);
            foreach (Entry e in pending.Values)
            {
                double dx = (double)e.Coord.X - (double)focus.X;
                double dy = (double)e.Coord.Y - (double)focus.Y;
                double dz = (double)e.Coord.Z - (double)focus.Z;
                double dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (dist > config.MaxDistanceClamp) dist = config.MaxDistanceClamp;
                double score = dist * config.DistanceWeight - (double)(currentTick - e.EnqueueTick) * config.WaitAgeWeight;
                list.Add(new RebuildJob(e.Coord, e.Revision, score));
            }
            list.Sort(CompareJobs);
            int take = list.Count < config.MaxPerFrame ? list.Count : config.MaxPerFrame;
            var res = new List<RebuildJob>(take);
            for (int i = 0; i < take; i++) { res.Add(list[i]); pending.Remove(list[i].Coord); }
            currentTick++;
            return res;
        }

        public bool TryAcceptResult(ChunkCoord coord, long revision)
        {
            long latest;
            return revision > 0 && latestRevisions.TryGetValue(coord, out latest) && latest == revision;
        }

        private int CompareJobs(RebuildJob a, RebuildJob b)
        {
            int c = a.Score.CompareTo(b.Score);
            if (c != 0) return c;
            c = pending[a.Coord].EnqueueTick.CompareTo(pending[b.Coord].EnqueueTick);
            if (c != 0) return c;
            c = a.Coord.X.CompareTo(b.Coord.X);
            if (c != 0) return c;
            c = a.Coord.Y.CompareTo(b.Coord.Y);
            return c != 0 ? c : a.Coord.Z.CompareTo(b.Coord.Z);
        }
    }
}
