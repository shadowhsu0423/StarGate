using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G040
{
    public static class SaveSlotTests
    {
        private static int _failures;
        private static void Check(bool cond, string name) { if (!cond) { _failures++; Console.Error.WriteLine("FAIL: " + name); } }
        public static int Main()
        {
            SaveSlotConfig clamped = new SaveSlotConfig(0, 0);
            Check(clamped.MaxSlots == 1 && clamped.MaxIdLength == 64, "config clamp");
            SaveSlotIndex idx = new SaveSlotIndex(new SaveSlotConfig(3, 16));
            IndexTransition t1 = idx.Upsert("slot.b", 100, FileHealth.Valid, FileHealth.Valid);
            IndexTransition t2 = t1.Index.Upsert("slot.a", 100, FileHealth.Valid, FileHealth.Missing);
            IndexTransition t3 = t2.Index.Upsert("slot.c", long.MaxValue, FileHealth.Corrupted, FileHealth.Corrupted);
            IList<SaveSlotEntry> list = t3.Index.ListSorted();
            Check(list.Count == 3 && list[0].SlotId == "slot.a" && list[1].SlotId == "slot.b" && list[2].SlotId == "slot.c", "sort usable/ticks/id");
            IndexTransition dup = t3.Index.Upsert("slot.b", 100, FileHealth.Valid, FileHealth.Valid);
            Check(dup.Ok && ReferenceEquals(dup.Index, t3.Index) && dup.Index.Find("slot.b").Revision == 1, "idempotent upsert");
            IndexTransition lim = t3.Index.Upsert("slot.d", 200, FileHealth.Valid, FileHealth.Valid);
            Check(!lim.Ok && lim.Error == IndexError.SlotLimitReached && ReferenceEquals(lim.Index, t3.Index), "slot limit atomic");
            IndexTransition badId = t3.Index.Upsert("   ", 200, FileHealth.Valid, FileHealth.Valid);
            IndexTransition badTs = t3.Index.Upsert("slot.a", -1, FileHealth.Valid, FileHealth.Valid);
            Check(!badId.Ok && badId.Error == IndexError.InvalidSlotId && !badTs.Ok && badTs.Error == IndexError.InvalidTimestamp, "boundary validation");
            IndexTransition corrupt = t3.Index.MarkPrimaryCorrupted("slot.b");
            Check(corrupt.Ok && corrupt.Index.Find("slot.b").ResolveLoadTarget() == SlotLoadTarget.Backup, "fallback to backup");
            IndexTransition corruptDup = corrupt.Index.MarkPrimaryCorrupted("slot.b");
            Check(corruptDup.Ok && ReferenceEquals(corruptDup.Index, corrupt.Index), "idempotent corrupt");
            IndexTransition rec = corrupt.Index.PromoteBackup("slot.b", 300);
            Check(rec.Ok && rec.Index.Find("slot.b").ResolveLoadTarget() == SlotLoadTarget.Primary && rec.Index.ListSorted()[0].SlotId == "slot.b", "promote backup");
            IndexTransition noBk = rec.Index.PromoteBackup("slot.c", 400);
            Check(!noBk.Ok && noBk.Error == IndexError.BackupUnavailable && ReferenceEquals(noBk.Index, rec.Index), "backup unavailable atomic");
            SaveSlotIndex snap = SaveSlotIndex.FromSnapshot(new SaveSlotConfig(2, 16), new SaveSlotEntry[] {
                null, new SaveSlotEntry("slot.max", 10, long.MaxValue, FileHealth.Valid, FileHealth.Valid),
                new SaveSlotEntry("slot.dup", 50, 1, FileHealth.Corrupted, FileHealth.Missing),
                new SaveSlotEntry("slot.dup", 50, 2, FileHealth.Corrupted, FileHealth.Valid),
                new SaveSlotEntry("slot.drop", 1, 1, FileHealth.Valid, FileHealth.Valid) });
            Check(snap.Count == 2 && snap.Find("slot.dup").ResolveLoadTarget() == SlotLoadTarget.Backup && snap.Find("slot.drop") == null, "snapshot dedupe/trim");
            IndexTransition ovf = snap.Upsert("slot.max", 20, FileHealth.Valid, FileHealth.Valid);
            Check(!ovf.Ok && ovf.Error == IndexError.RevisionOverflow && ReferenceEquals(ovf.Index, snap), "revision overflow");
            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
