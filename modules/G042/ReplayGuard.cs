using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G042
{
    public enum ReplayDecision { Accepted = 0, Duplicate = 1, Conflict = 2, InvalidInput = 3 }

    public struct ReplayGuardConfig
    {
        public readonly int MaxEntries;
        public readonly long WindowTicks;
        public ReplayGuardConfig(int maxEntries, long windowTicks)
        {
            if (maxEntries <= 0) throw new ArgumentOutOfRangeException("maxEntries");
            if (windowTicks < 0) throw new ArgumentOutOfRangeException("windowTicks");
            MaxEntries = maxEntries;
            WindowTicks = windowTicks;
        }
    }

    public struct ReplayResult
    {
        public readonly ReplayDecision Decision;
        public readonly int CachedCount;
        public readonly ulong StoredFingerprint;
        public ReplayResult(ReplayDecision decision, int cachedCount, ulong storedFingerprint)
        {
            Decision = decision; CachedCount = cachedCount; StoredFingerprint = storedFingerprint;
        }
    }

    public sealed class ReplayGuard
    {
        private struct Entry
        {
            public readonly ulong Fingerprint;
            public readonly long RecordedTick;
            public Entry(ulong fingerprint, long recordedTick) { Fingerprint = fingerprint; RecordedTick = recordedTick; }
        }

        private readonly ReplayGuardConfig _config;
        private readonly Dictionary<string, Entry> _entries;
        private readonly Queue<string> _order;
        private long _lastTick;
        private bool _hasTick;

        public ReplayGuard(ReplayGuardConfig config)
        {
            if (config.MaxEntries <= 0 || config.WindowTicks < 0) throw new ArgumentException("Invalid config.", "config");
            _config = config;
            _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
            _order = new Queue<string>();
        }

        public int Count { get { return _entries.Count; } }
        public long LastTick { get { return _lastTick; } }

        public ReplayResult Evaluate(string commandId, ulong payloadFingerprint, long nowTick)
        {
            if (string.IsNullOrEmpty(commandId) || nowTick < 0 || (_hasTick && nowTick < _lastTick))
                return new ReplayResult(ReplayDecision.InvalidInput, _entries.Count, 0UL);
            _lastTick = nowTick;
            _hasTick = true;
            PruneExpired(nowTick);
            Entry existing;
            if (_entries.TryGetValue(commandId, out existing))
            {
                ReplayDecision d = existing.Fingerprint == payloadFingerprint ? ReplayDecision.Duplicate : ReplayDecision.Conflict;
                return new ReplayResult(d, _entries.Count, existing.Fingerprint);
            }
            while (_entries.Count >= _config.MaxEntries && _order.Count > 0)
                _entries.Remove(_order.Dequeue());
            _entries.Add(commandId, new Entry(payloadFingerprint, nowTick));
            _order.Enqueue(commandId);
            return new ReplayResult(ReplayDecision.Accepted, _entries.Count, payloadFingerprint);
        }

        public void Reset()
        {
            _entries.Clear(); _order.Clear(); _lastTick = 0; _hasTick = false;
        }

        public static ulong ComputeFingerprint(string payload)
        {
            if (payload == null) return 0UL;
            ulong hash = 14695981039346656037UL;
            unchecked
            {
                for (int i = 0; i < payload.Length; i++)
                {
                    char c = payload[i];
                    hash = (hash ^ (byte)(c & 0xFF)) * 1099511628211UL;
                    hash = (hash ^ (byte)(c >> 8)) * 1099511628211UL;
                }
            }
            return hash;
        }

        private void PruneExpired(long nowTick)
        {
            if (_config.WindowTicks == 0) return;
            while (_order.Count > 0 && nowTick - _entries[_order.Peek()].RecordedTick >= _config.WindowTicks)
                _entries.Remove(_order.Dequeue());
        }
    }
}
