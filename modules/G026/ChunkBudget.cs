using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G026
{
    public enum BudgetError { None = 0, InvalidSize = 1, AlreadyLoaded = 2, NotFound = 3, ExceedsMaxBudget = 4, DirtyProtected = 5 }

    public struct ChunkCoord : IEquatable<ChunkCoord>
    {
        public readonly int X, Y, Z;
        public ChunkCoord(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(ChunkCoord other) { return X == other.X && Y == other.Y && Z == other.Z; }
        public override bool Equals(object obj) { return obj is ChunkCoord && Equals((ChunkCoord)obj); }
        public override int GetHashCode() { unchecked { return ((X * 397) ^ Y) * 397 ^ Z; } }
        public static decimal DistanceSquared(ChunkCoord a, ChunkCoord b)
        {
            decimal dx = (decimal)a.X - b.X, dy = (decimal)a.Y - b.Y, dz = (decimal)a.Z - b.Z;
            return dx * dx + dy * dy + dz * dz;
        }
    }

    public sealed class BudgetResult
    {
        public BudgetError Error { get; private set; }
        public ChunkCoord[] Evicted { get; private set; }
        public bool Ok { get { return Error == BudgetError.None; } }
        public BudgetResult(BudgetError error, ChunkCoord[] evicted) { Error = error; Evicted = evicted ?? new ChunkCoord[0]; }
    }

    public sealed class ChunkBudget
    {
        private sealed class Entry { public ChunkCoord Coord; public long Bytes; public bool IsDirty; public long Seq; }
        private readonly Dictionary<ChunkCoord, Entry> _entries = new Dictionary<ChunkCoord, Entry>();
        private long _seq;

        public long MaxBudgetBytes { get; private set; }
        public int ChunkSizeCells { get; private set; }
        public long UsedBytes { get; private set; }
        public int LoadedCount { get { return _entries.Count; } }

        public ChunkBudget(long maxBudgetBytes, int chunkSizeCells)
        {
            if (maxBudgetBytes <= 0) { throw new ArgumentOutOfRangeException("maxBudgetBytes"); }
            if (chunkSizeCells <= 0) { throw new ArgumentOutOfRangeException("chunkSizeCells"); }
            MaxBudgetBytes = maxBudgetBytes;
            ChunkSizeCells = chunkSizeCells;
        }

        public bool Contains(ChunkCoord coord) { return _entries.ContainsKey(coord); }
        public bool IsDirty(ChunkCoord coord)
        {
            Entry e;
            return _entries.TryGetValue(coord, out e) && e.IsDirty;
        }

        public BudgetResult TryLoad(ChunkCoord coord, long sizeBytes, ChunkCoord anchor, bool isDirty)
        {
            if (sizeBytes <= 0) { return new BudgetResult(BudgetError.InvalidSize, null); }
            if (_entries.ContainsKey(coord)) { return new BudgetResult(BudgetError.AlreadyLoaded, null); }
            if (sizeBytes > MaxBudgetBytes) { return new BudgetResult(BudgetError.ExceedsMaxBudget, null); }

            long available = MaxBudgetBytes - UsedBytes, freed = 0;
            List<Entry> victims = new List<Entry>();
            if (sizeBytes > available)
            {
                long deficit = sizeBytes - available;
                List<Entry> clean = new List<Entry>();
                foreach (Entry e in _entries.Values) { if (!e.IsDirty) { clean.Add(e); } }
                clean.Sort(delegate(Entry a, Entry b)
                {
                    int cmp = ChunkCoord.DistanceSquared(b.Coord, anchor).CompareTo(ChunkCoord.DistanceSquared(a.Coord, anchor));
                    if (cmp != 0) { return cmp; }
                    cmp = a.Seq.CompareTo(b.Seq);
                    if (cmp != 0) { return cmp; }
                    cmp = a.Coord.X.CompareTo(b.Coord.X);
                    if (cmp != 0) { return cmp; }
                    cmp = a.Coord.Y.CompareTo(b.Coord.Y);
                    return cmp != 0 ? cmp : a.Coord.Z.CompareTo(b.Coord.Z);
                });
                for (int i = 0; i < clean.Count && freed < deficit; i++) { victims.Add(clean[i]); freed += clean[i].Bytes; }
                if (freed < deficit) { return new BudgetResult(BudgetError.DirtyProtected, null); }
            }

            ChunkCoord[] evicted = new ChunkCoord[victims.Count];
            for (int i = 0; i < victims.Count; i++) { _entries.Remove(victims[i].Coord); evicted[i] = victims[i].Coord; }
            UsedBytes = UsedBytes - freed + sizeBytes;
            unchecked { _seq++; }
            _entries.Add(coord, new Entry { Coord = coord, Bytes = sizeBytes, IsDirty = isDirty, Seq = _seq });
            return new BudgetResult(BudgetError.None, evicted);
        }

        public BudgetError SetDirty(ChunkCoord coord, bool isDirty)
        {
            Entry e;
            if (!_entries.TryGetValue(coord, out e)) { return BudgetError.NotFound; }
            e.IsDirty = isDirty;
            unchecked { _seq++; }
            e.Seq = _seq;
            return BudgetError.None;
        }

        public BudgetError TryUnload(ChunkCoord coord, bool force)
        {
            Entry e;
            if (!_entries.TryGetValue(coord, out e)) { return BudgetError.NotFound; }
            if (e.IsDirty && !force) { return BudgetError.DirtyProtected; }
            _entries.Remove(coord);
            UsedBytes -= e.Bytes;
            return BudgetError.None;
        }
    }
}
