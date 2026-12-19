using System;
using System.Collections.Generic;

namespace StarGate.Proposals.RecoveryLedger
{
    public enum TombstoneState { Open = 0, Claiming = 1, Claimed = 2 }

    public enum ClaimStatus
    {
        Granted = 0, DuplicateRequest = 1, AlreadyClaimed = 2, WrongOwner = 3,
        InsufficientCapacity = 4, Busy = 5, NotFound = 6, InvalidInput = 7
    }

    public sealed class RecoveryConfig
    {
        public int MaxTombstones { get; set; }
        public int MaxIdLength { get; set; }
        public int MaxItemsPerTombstone { get; set; }
        public int MaxRequestHistory { get; set; }
        public RecoveryConfig() { MaxTombstones = 128; MaxIdLength = 64; MaxItemsPerTombstone = 64; MaxRequestHistory = 128; }
    }

    public sealed class TombstoneSnapshot
    {
        public string TombstoneId { get; set; }
        public string OwnerId { get; set; }
        public int ItemCount { get; set; }
        public TombstoneState State { get; set; }
        public string ClaimedByRequestId { get; set; }
    }

    public sealed class RecoveryLedger
    {
        private sealed class Entry
        {
            public string TombstoneId, OwnerId, ClaimedByRequestId;
            public int ItemCount;
            public TombstoneState State;
        }

        private readonly object _sync = new object();
        private readonly RecoveryConfig _config;
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly Queue<string> _requestOrder = new Queue<string>();
        private readonly Dictionary<string, bool> _grantedRequests = new Dictionary<string, bool>();

        public RecoveryLedger(RecoveryConfig config) { _config = config ?? new RecoveryConfig(); }
        private bool IsValidId(string id) { return !string.IsNullOrEmpty(id) && id.Length <= _config.MaxIdLength; }

        public bool RegisterTombstone(string tombstoneId, string ownerId, int itemCount)
        {
            if (!IsValidId(tombstoneId) || !IsValidId(ownerId) || itemCount <= 0 || itemCount > _config.MaxItemsPerTombstone) return false;
            lock (_sync)
            {
                if (_entries.Count >= _config.MaxTombstones || _entries.ContainsKey(tombstoneId)) return false;
                _entries.Add(tombstoneId, new Entry { TombstoneId = tombstoneId, OwnerId = ownerId, ItemCount = itemCount, State = TombstoneState.Open });
                return true;
            }
        }

        public ClaimStatus TryClaim(string tombstoneId, string actorId, string requestId, int freeSlots, Func<int, bool> tryCommitInventory, out int grantedCount)
        {
            grantedCount = 0;
            if (!IsValidId(tombstoneId) || !IsValidId(actorId) || !IsValidId(requestId) || freeSlots < 0) return ClaimStatus.InvalidInput;
            int itemsToGrant;
            lock (_sync)
            {
                if (_grantedRequests.ContainsKey(requestId)) return ClaimStatus.DuplicateRequest;
                Entry e;
                if (!_entries.TryGetValue(tombstoneId, out e)) return ClaimStatus.NotFound;
                if (!string.Equals(e.OwnerId, actorId, StringComparison.Ordinal)) return ClaimStatus.WrongOwner;
                if (e.State == TombstoneState.Claimed) return ClaimStatus.AlreadyClaimed;
                if (e.State == TombstoneState.Claiming) return ClaimStatus.Busy;
                if (freeSlots < e.ItemCount) return ClaimStatus.InsufficientCapacity;
                e.State = TombstoneState.Claiming;
                itemsToGrant = e.ItemCount;
            }
            bool committed = false;
            try { committed = tryCommitInventory == null || tryCommitInventory(itemsToGrant); } catch { committed = false; }
            lock (_sync)
            {
                Entry e = _entries[tombstoneId];
                if (!committed) { e.State = TombstoneState.Open; return ClaimStatus.InsufficientCapacity; }
                e.State = TombstoneState.Claimed;
                e.ClaimedByRequestId = requestId;
                RecordRequest(requestId);
                grantedCount = itemsToGrant;
                return ClaimStatus.Granted;
            }
        }

        private void RecordRequest(string requestId)
        {
            if (_config.MaxRequestHistory <= 0 || _grantedRequests.ContainsKey(requestId)) return;
            if (_requestOrder.Count >= _config.MaxRequestHistory) _grantedRequests.Remove(_requestOrder.Dequeue());
            _requestOrder.Enqueue(requestId);
            _grantedRequests[requestId] = true;
        }

        public List<TombstoneSnapshot> ExportSnapshots()
        {
            lock (_sync)
            {
                List<TombstoneSnapshot> list = new List<TombstoneSnapshot>(_entries.Count);
                foreach (Entry e in _entries.Values)
                    list.Add(new TombstoneSnapshot { TombstoneId = e.TombstoneId, OwnerId = e.OwnerId, ItemCount = e.ItemCount, State = e.State == TombstoneState.Claiming ? TombstoneState.Open : e.State, ClaimedByRequestId = e.ClaimedByRequestId });
                return list;
            }
        }

        public bool LoadSnapshots(IList<TombstoneSnapshot> snapshots)
        {
            if (snapshots == null || snapshots.Count > _config.MaxTombstones) return false;
            Dictionary<string, Entry> next = new Dictionary<string, Entry>(snapshots.Count);
            List<string> reqs = new List<string>();
            for (int i = 0; i < snapshots.Count; i++)
            {
                TombstoneSnapshot s = snapshots[i];
                if (s == null || !IsValidId(s.TombstoneId) || !IsValidId(s.OwnerId) || s.ItemCount <= 0 || s.ItemCount > _config.MaxItemsPerTombstone || next.ContainsKey(s.TombstoneId)) return false;
                TombstoneState st = s.State == TombstoneState.Claimed ? TombstoneState.Claimed : TombstoneState.Open;
                string req = st == TombstoneState.Claimed ? s.ClaimedByRequestId : null;
                if (st == TombstoneState.Claimed && IsValidId(req)) reqs.Add(req);
                next.Add(s.TombstoneId, new Entry { TombstoneId = s.TombstoneId, OwnerId = s.OwnerId, ItemCount = s.ItemCount, State = st, ClaimedByRequestId = req });
            }
            lock (_sync)
            {
                _entries.Clear(); foreach (KeyValuePair<string, Entry> kv in next) _entries.Add(kv.Key, kv.Value);
                _requestOrder.Clear(); _grantedRequests.Clear();
                for (int i = 0; i < reqs.Count; i++) RecordRequest(reqs[i]);
                return true;
            }
        }
    }
}
