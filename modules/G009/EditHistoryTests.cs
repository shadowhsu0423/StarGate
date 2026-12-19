using System;
using System.Collections.Generic;

namespace StarGate.Proposals.EditHistory
{
    internal sealed class MockStore : ITerrainStore
    {
        private readonly Dictionary<int, int> cells = new Dictionary<int, int>();
        public int ChunkSize { get { return 32; } }
        public long Version { get; private set; }

        private int Key(int x, int y, int z) { return x + 32 * (y + 32 * z); }

        public bool TryGet(int x, int y, int z, out int value)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32 || z < 0 || z >= 32) { value = 0; return false; }
            if (!cells.TryGetValue(Key(x, y, z), out value)) value = 0;
            return true;
        }

        public bool TrySetBatch(IList<VoxelEdit> edits, long expectedVersion, out long newVersion)
        {
            if (expectedVersion != Version) { newVersion = Version; return false; }
            for (int i = 0; i < edits.Count; i++) cells[Key(edits[i].X, edits[i].Y, edits[i].Z)] = edits[i].NewValue;
            Version++;
            newVersion = Version;
            return true;
        }

        public void ExternalWrite(int x, int y, int z, int value) { cells[Key(x, y, z)] = value; Version++; }
    }

    public static class EditHistoryTests
    {
        private static int failures;
        private static void Check(bool cond, string name)
        {
            if (!cond) { failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            MockStore s = new MockStore();
            EditHistory h = new EditHistory(s, 2, 4);
            int v;
            Check(h.Commit(new[] { new VoxelEdit(1, 2, 3, 0, 5), new VoxelEdit(1, 2, 3, 5, 9) }, s.Version) == EditStatus.Ok, "dup");
            s.TryGet(1, 2, 3, out v); Check(v == 9, "dup_val");
            Check(h.Undo() == EditStatus.Ok, "undo1");
            s.TryGet(1, 2, 3, out v); Check(v == 0, "undo1_val");
            Check(h.Redo() == EditStatus.Ok, "redo1");
            s.TryGet(1, 2, 3, out v); Check(v == 9, "redo1_val");
            long verBefore = s.Version;
            Check(h.Commit(new[] { new VoxelEdit(0, 0, 0, 0, 7), new VoxelEdit(32, 0, 0, 0, 1) }, s.Version) == EditStatus.OutOfBounds, "oob");
            s.TryGet(0, 0, 0, out v); Check(v == 0 && s.Version == verBefore, "no_partial");
            Check(h.Commit(new VoxelEdit[5], s.Version) == EditStatus.BatchLimitExceeded, "batch_limit");
            Check(h.Undo() == EditStatus.Ok, "undo_branch");
            Check(h.Commit(new[] { new VoxelEdit(2, 0, 0, 0, 3) }, s.Version) == EditStatus.Ok, "branch_commit");
            Check(h.RedoCount == 0 && h.Redo() == EditStatus.NothingToRedo, "branch_clear_redo");
            Check(h.Commit(new[] { new VoxelEdit(3, 0, 0, 0, 4) }, s.Version) == EditStatus.Ok, "cap2");
            Check(h.Commit(new[] { new VoxelEdit(4, 0, 0, 0, 5) }, s.Version) == EditStatus.Ok, "cap3");
            Check(h.UndoCount == 2, "cap_trunc");
            Check(h.Undo() == EditStatus.Ok && h.Undo() == EditStatus.Ok && h.Undo() == EditStatus.NothingToUndo, "cap_undo_limit");
            Check(h.Redo() == EditStatus.Ok, "redo_before_ext");
            s.ExternalWrite(3, 0, 0, 99);
            Check(h.Commit(new[] { new VoxelEdit(3, 0, 0, 4, 8) }, s.Version - 1) == EditStatus.VersionConflict, "ext_commit");
            Check(h.Undo() == EditStatus.VersionConflict, "ext_undo");
            Check(h.Redo() == EditStatus.VersionConflict, "ext_redo");
            s.TryGet(3, 0, 0, out v); Check(v == 99, "ext_preserved");
            return failures == 0 ? 0 : 1;
        }
    }
}
