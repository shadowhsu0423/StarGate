using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G040
{
    public enum FileHealth { Missing = 0, Valid = 1, Corrupted = 2 }
    public enum SlotLoadTarget { None = 0, Backup = 1, Primary = 2 }
    public enum IndexError { None, InvalidSlotId, InvalidTimestamp, SlotLimitReached, RevisionOverflow, SlotNotFound, BackupUnavailable }
    public sealed class SaveSlotConfig
    {
        public int MaxSlots { get; private set; }
        public int MaxIdLength { get; private set; }
        public SaveSlotConfig(int maxSlots, int maxIdLength) { MaxSlots = maxSlots > 0 ? maxSlots : 1; MaxIdLength = maxIdLength > 0 ? maxIdLength : 64; }
    }

    public sealed class SaveSlotEntry
    {
        public string SlotId { get; private set; }
        public long UpdatedUtcTicks { get; private set; }
        public long Revision { get; private set; }
        public FileHealth Primary { get; private set; }
        public FileHealth Backup { get; private set; }
        public SaveSlotEntry(string slotId, long updatedUtcTicks, long revision, FileHealth primary, FileHealth backup) { SlotId = slotId; UpdatedUtcTicks = updatedUtcTicks; Revision = revision; Primary = primary; Backup = backup; }
        public SlotLoadTarget ResolveLoadTarget() { return Primary == FileHealth.Valid ? SlotLoadTarget.Primary : (Backup == FileHealth.Valid ? SlotLoadTarget.Backup : SlotLoadTarget.None); }
        public bool IsUsable() { return ResolveLoadTarget() != SlotLoadTarget.None; }
    }
    public sealed class IndexTransition
    {
        public bool Ok { get; private set; }
        public IndexError Error { get; private set; }
        public SaveSlotIndex Index { get; private set; }
        public IndexTransition(bool ok, IndexError error, SaveSlotIndex index) { Ok = ok; Error = error; Index = index; }
    }

    public sealed class SaveSlotIndex
    {
        private readonly SaveSlotConfig _config;
        private readonly SaveSlotEntry[] _entries;
        public SaveSlotConfig Config { get { return _config; } }
        public int Count { get { return _entries.Length; } }
        public SaveSlotIndex(SaveSlotConfig config) : this(config, new SaveSlotEntry[0]) { }
        private SaveSlotIndex(SaveSlotConfig config, SaveSlotEntry[] entries) { _config = config ?? new SaveSlotConfig(16, 64); _entries = entries; }
        public IList<SaveSlotEntry> ListSorted()
        {
            SaveSlotEntry[] copy = new SaveSlotEntry[_entries.Length];
            Array.Copy(_entries, copy, _entries.Length);
            return Array.AsReadOnly(copy);
        }
        public SaveSlotEntry Find(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return null;
            for (int i = 0; i < _entries.Length; i++)
                if (string.Equals(_entries[i].SlotId, slotId, StringComparison.Ordinal)) return _entries[i];
            return null;
        }
        public IndexTransition Upsert(string slotId, long updatedUtcTicks, FileHealth primary, FileHealth backup)
        {
            if (string.IsNullOrWhiteSpace(slotId) || slotId.Length > _config.MaxIdLength) return Fail(IndexError.InvalidSlotId);
            if (updatedUtcTicks < 0) return Fail(IndexError.InvalidTimestamp);
            SaveSlotEntry cur = Find(slotId);
            if (cur == null && _entries.Length >= _config.MaxSlots) return Fail(IndexError.SlotLimitReached);
            if (cur != null && cur.UpdatedUtcTicks == updatedUtcTicks && cur.Primary == primary && cur.Backup == backup) return Ok(this);
            if (cur != null && cur.Revision == long.MaxValue) return Fail(IndexError.RevisionOverflow);
            long rev = cur == null ? 1 : cur.Revision + 1;
            return Ok(BuildWith(new SaveSlotEntry(slotId, updatedUtcTicks, rev, primary, backup), cur != null));
        }
        public IndexTransition MarkPrimaryCorrupted(string slotId)
        {
            SaveSlotEntry cur = Find(slotId);
            if (cur == null) return Fail(IndexError.SlotNotFound);
            if (cur.Primary == FileHealth.Corrupted) return Ok(this);
            if (cur.Revision == long.MaxValue) return Fail(IndexError.RevisionOverflow);
            return Ok(BuildWith(new SaveSlotEntry(cur.SlotId, cur.UpdatedUtcTicks, cur.Revision + 1, FileHealth.Corrupted, cur.Backup), true));
        }
        public IndexTransition PromoteBackup(string slotId, long recoveredUtcTicks)
        {
            if (recoveredUtcTicks < 0) return Fail(IndexError.InvalidTimestamp);
            SaveSlotEntry cur = Find(slotId);
            if (cur == null) return Fail(IndexError.SlotNotFound);
            if (cur.Backup != FileHealth.Valid) return Fail(IndexError.BackupUnavailable);
            if (cur.Revision == long.MaxValue) return Fail(IndexError.RevisionOverflow);
            return Ok(BuildWith(new SaveSlotEntry(cur.SlotId, recoveredUtcTicks, cur.Revision + 1, FileHealth.Valid, FileHealth.Valid), true));
        }
        public static SaveSlotIndex FromSnapshot(SaveSlotConfig config, IEnumerable<SaveSlotEntry> rawEntries)
        {
            SaveSlotConfig cfg = config ?? new SaveSlotConfig(16, 64);
            Dictionary<string, SaveSlotEntry> map = new Dictionary<string, SaveSlotEntry>(StringComparer.Ordinal);
            if (rawEntries != null)
            {
                foreach (SaveSlotEntry e in rawEntries)
                {
                    if (e == null || string.IsNullOrWhiteSpace(e.SlotId) || e.SlotId.Length > cfg.MaxIdLength || e.UpdatedUtcTicks < 0 || e.Revision < 0) continue;
                    SaveSlotEntry cur;
                    if (!map.TryGetValue(e.SlotId, out cur) || IsNewer(e, cur)) map[e.SlotId] = e;
                }
            }
            List<SaveSlotEntry> list = new List<SaveSlotEntry>(map.Values);
            list.Sort(CompareEntries);
            if (list.Count > cfg.MaxSlots) list.RemoveRange(cfg.MaxSlots, list.Count - cfg.MaxSlots);
            return new SaveSlotIndex(cfg, list.ToArray());
        }
        private IndexTransition Ok(SaveSlotIndex next) { return new IndexTransition(true, IndexError.None, next); }
        private IndexTransition Fail(IndexError error) { return new IndexTransition(false, error, this); }
        private SaveSlotIndex BuildWith(SaveSlotEntry entry, bool replacing)
        {
            SaveSlotEntry[] next = new SaveSlotEntry[replacing ? _entries.Length : _entries.Length + 1];
            int idx = 0;
            for (int i = 0; i < _entries.Length; i++)
                if (!string.Equals(_entries[i].SlotId, entry.SlotId, StringComparison.Ordinal)) next[idx++] = _entries[i];
            next[idx] = entry;
            Array.Sort(next, CompareEntries);
            return new SaveSlotIndex(_config, next);
        }
        private static bool IsNewer(SaveSlotEntry a, SaveSlotEntry b)
        {
            int c = a.Revision.CompareTo(b.Revision);
            if (c != 0) return c > 0;
            c = a.UpdatedUtcTicks.CompareTo(b.UpdatedUtcTicks);
            return c != 0 ? c > 0 : a.ResolveLoadTarget() > b.ResolveLoadTarget();
        }
        private static int CompareEntries(SaveSlotEntry a, SaveSlotEntry b)
        {
            int c = b.IsUsable().CompareTo(a.IsUsable());
            if (c != 0) return c;
            c = b.UpdatedUtcTicks.CompareTo(a.UpdatedUtcTicks);
            if (c != 0) return c;
            c = b.Revision.CompareTo(a.Revision);
            return c != 0 ? c : string.CompareOrdinal(a.SlotId, b.SlotId);
        }
    }
}
