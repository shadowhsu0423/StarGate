using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G077
{
    public enum SessionPhase { Idle = 0, Active = 1, Closed = 2 }
    public enum SessionOutcome { None = 0, AbortedEarly = 1, CompletedObservation = 2 }
    public enum MetricEventKind { ChunkVisited = 1, CameraSwitched = 2, BatchCrafted = 3, PlayerDied = 4, BackpackRecovered = 5, ItemBroken = 6 }
    public enum MetricError { None = 0, InvalidState = 1, InvalidInput = 2, DuplicateEvent = 3, Overflow = 4, CapacityReached = 5 }

    public sealed class MetricsConfig
    {
        public int MinObservationSeconds { get; private set; }
        public int MinChunkVisits { get; private set; }
        public int MaxSessionSeconds { get; private set; }
        public int MaxEvents { get; private set; }
        public MetricsConfig(int minObservationSeconds, int minChunkVisits, int maxSessionSeconds, int maxEvents)
        {
            MinObservationSeconds = minObservationSeconds; MinChunkVisits = minChunkVisits;
            MaxSessionSeconds = maxSessionSeconds; MaxEvents = maxEvents;
        }
        public bool IsValid()
        {
            return MinObservationSeconds > 0 && MinChunkVisits >= 0
                && MaxSessionSeconds >= MinObservationSeconds && MaxEvents > 0;
        }
    }

    public sealed class PlaytestSnapshot
    {
        public SessionPhase Phase { get; private set; }
        public SessionOutcome Outcome { get; private set; }
        public int ElapsedSeconds { get; private set; }
        public int EventCount { get; private set; }
        public int ChunkVisits { get; private set; }
        public int CameraSwitches { get; private set; }
        public int BatchCrafts { get; private set; }
        public int Deaths { get; private set; }
        public int BackpackRecoveries { get; private set; }
        public int ItemsBroken { get; private set; }
        internal PlaytestSnapshot(SessionPhase phase, SessionOutcome outcome, int elapsedSeconds, int eventCount, int[] counts)
        {
            Phase = phase; Outcome = outcome; ElapsedSeconds = elapsedSeconds; EventCount = eventCount;
            ChunkVisits = counts[1]; CameraSwitches = counts[2]; BatchCrafts = counts[3];
            Deaths = counts[4]; BackpackRecoveries = counts[5]; ItemsBroken = counts[6];
        }
    }

    public sealed class PlaytestMetricsMachine
    {
        private readonly MetricsConfig _config;
        private readonly HashSet<long> _seenIds = new HashSet<long>();
        private readonly int[] _counts = new int[7];
        private SessionPhase _phase = SessionPhase.Idle;
        private SessionOutcome _outcome = SessionOutcome.None;
        private int _elapsedSeconds;
        private int _eventCount;
        public PlaytestMetricsMachine(MetricsConfig config)
        {
            if (config == null || !config.IsValid()) throw new ArgumentException("Invalid config.", "config");
            _config = config;
        }
        public MetricError StartSession()
        {
            if (_phase != SessionPhase.Idle) return MetricError.InvalidState;
            _phase = SessionPhase.Active;
            return MetricError.None;
        }
        public MetricError RecordEvent(long eventId, MetricEventKind kind, int amount, int deltaSeconds)
        {
            if (_phase != SessionPhase.Active) return MetricError.InvalidState;
            int idx = (int)kind;
            if (eventId <= 0 || amount <= 0 || deltaSeconds < 0 || idx < 1 || idx >= _counts.Length) return MetricError.InvalidInput;
            if (_seenIds.Contains(eventId)) return MetricError.DuplicateEvent;
            if (_eventCount >= _config.MaxEvents) return MetricError.CapacityReached;
            if (deltaSeconds > _config.MaxSessionSeconds - _elapsedSeconds) return MetricError.Overflow;
            if (amount > int.MaxValue - _counts[idx]) return MetricError.Overflow;
            _seenIds.Add(eventId);
            _eventCount++;
            _elapsedSeconds += deltaSeconds;
            _counts[idx] += amount;
            return MetricError.None;
        }
        public MetricError FinishSession(long eventId, int finalDeltaSeconds, bool explicitComplete)
        {
            if (_phase != SessionPhase.Active) return MetricError.InvalidState;
            if (eventId <= 0 || finalDeltaSeconds < 0) return MetricError.InvalidInput;
            if (_seenIds.Contains(eventId)) return MetricError.DuplicateEvent;
            if (finalDeltaSeconds > _config.MaxSessionSeconds - _elapsedSeconds) return MetricError.Overflow;
            _seenIds.Add(eventId);
            _elapsedSeconds += finalDeltaSeconds;
            bool complete = explicitComplete && _elapsedSeconds >= _config.MinObservationSeconds
                && _counts[(int)MetricEventKind.ChunkVisited] >= _config.MinChunkVisits;
            _outcome = complete ? SessionOutcome.CompletedObservation : SessionOutcome.AbortedEarly;
            _phase = SessionPhase.Closed;
            return MetricError.None;
        }
        public void Reset()
        {
            _seenIds.Clear(); Array.Clear(_counts, 0, _counts.Length);
            _phase = SessionPhase.Idle; _outcome = SessionOutcome.None;
            _elapsedSeconds = 0; _eventCount = 0;
        }
        public PlaytestSnapshot GetSnapshot()
        {
            return new PlaytestSnapshot(_phase, _outcome, _elapsedSeconds, _eventCount, _counts);
        }
    }
}
