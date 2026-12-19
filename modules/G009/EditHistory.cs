using System;
using System.Collections.Generic;

namespace StarGate.Proposals.EditHistory
{
    public enum EditStatus
    {
        Ok, OutOfBounds, BatchLimitExceeded, InvalidInput, VersionConflict, NothingToUndo, NothingToRedo
    }

    public struct VoxelEdit
    {
        public readonly int X, Y, Z, OldValue, NewValue;
        public VoxelEdit(int x, int y, int z, int oldValue, int newValue)
        {
            X = x; Y = y; Z = z; OldValue = oldValue; NewValue = newValue;
        }
    }

    public interface ITerrainStore
    {
        int ChunkSize { get; }
        long Version { get; }
        bool TryGet(int x, int y, int z, out int value);
        bool TrySetBatch(IList<VoxelEdit> edits, long expectedVersion, out long newVersion);
    }

    public sealed class EditHistory
    {
        private readonly ITerrainStore store;
        private readonly int maxCapacity;
        private readonly int maxBatchSize;
        private readonly List<IList<VoxelEdit>> entries = new List<IList<VoxelEdit>>();
        private int cursor;
        private long lastVersion;

        public EditHistory(ITerrainStore store, int maxCapacity, int maxBatchSize)
        {
            if (store == null) throw new ArgumentNullException("store");
            this.store = store;
            this.maxCapacity = Math.Max(1, maxCapacity);
            this.maxBatchSize = Math.Max(1, maxBatchSize);
            this.lastVersion = store.Version;
        }

        public int UndoCount { get { return cursor; } }
        public int RedoCount { get { return entries.Count - cursor; } }

        public EditStatus Commit(IList<VoxelEdit> edits, long expectedVersion)
        {
            if (edits == null || edits.Count == 0) return EditStatus.InvalidInput;
            if (edits.Count > maxBatchSize) return EditStatus.BatchLimitExceeded;
            if (store.Version != expectedVersion) return EditStatus.VersionConflict;
            int size = store.ChunkSize;
            if (size <= 0) return EditStatus.InvalidInput;
            Dictionary<int, VoxelEdit> map = new Dictionary<int, VoxelEdit>();
            List<int> order = new List<int>();
            for (int i = 0; i < edits.Count; i++)
            {
                VoxelEdit e = edits[i];
                if (e.X < 0 || e.X >= size || e.Y < 0 || e.Y >= size || e.Z < 0 || e.Z >= size)
                    return EditStatus.OutOfBounds;
                int key = e.X + size * (e.Y + size * e.Z);
                VoxelEdit prev;
                if (map.TryGetValue(key, out prev))
                {
                    map[key] = new VoxelEdit(e.X, e.Y, e.Z, prev.OldValue, e.NewValue);
                }
                else
                {
                    int cur;
                    if (!store.TryGet(e.X, e.Y, e.Z, out cur)) return EditStatus.OutOfBounds;
                    map[key] = new VoxelEdit(e.X, e.Y, e.Z, cur, e.NewValue);
                    order.Add(key);
                }
            }
            List<VoxelEdit> batch = new List<VoxelEdit>(order.Count);
            for (int i = 0; i < order.Count; i++) batch.Add(map[order[i]]);
            long newVer;
            if (!store.TrySetBatch(batch, expectedVersion, out newVer)) return EditStatus.VersionConflict;
            if (expectedVersion != lastVersion) { entries.Clear(); cursor = 0; }
            if (cursor < entries.Count) entries.RemoveRange(cursor, entries.Count - cursor);
            entries.Add(batch);
            if (entries.Count > maxCapacity) entries.RemoveAt(0);
            cursor = entries.Count;
            lastVersion = newVer;
            return EditStatus.Ok;
        }

        public EditStatus Undo()
        {
            if (cursor <= 0) return EditStatus.NothingToUndo;
            if (store.Version != lastVersion) return EditStatus.VersionConflict;
            IList<VoxelEdit> src = entries[cursor - 1];
            List<VoxelEdit> rev = new List<VoxelEdit>(src.Count);
            for (int i = src.Count - 1; i >= 0; i--)
            {
                VoxelEdit e = src[i];
                rev.Add(new VoxelEdit(e.X, e.Y, e.Z, e.NewValue, e.OldValue));
            }
            long newVer;
            if (!store.TrySetBatch(rev, lastVersion, out newVer)) return EditStatus.VersionConflict;
            cursor--;
            lastVersion = newVer;
            return EditStatus.Ok;
        }

        public EditStatus Redo()
        {
            if (cursor >= entries.Count) return EditStatus.NothingToRedo;
            if (store.Version != lastVersion) return EditStatus.VersionConflict;
            long newVer;
            if (!store.TrySetBatch(entries[cursor], lastVersion, out newVer)) return EditStatus.VersionConflict;
            cursor++;
            lastVersion = newVer;
            return EditStatus.Ok;
        }
    }
}
