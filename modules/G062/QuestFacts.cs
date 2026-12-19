using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G062
{
    public enum QuestStatus { Ok, InvalidInput, AlreadyAccepted, NotAccepted, NotCompleted, AlreadyClaimed, Overflow }

    public sealed class QuestSpec
    {
        public string QuestId { get; private set; }
        public string FactKey { get; private set; }
        public int RequiredCount { get; private set; }
        public int RewardAmount { get; private set; }
        public bool AllowPreCompletion { get; private set; }

        public QuestSpec(string questId, string factKey, int requiredCount, int rewardAmount, bool allowPreCompletion)
        {
            QuestId = questId; FactKey = factKey;
            RequiredCount = requiredCount; RewardAmount = rewardAmount; AllowPreCompletion = allowPreCompletion;
        }
    }

    public sealed class QuestState
    {
        internal readonly Dictionary<string, int> Facts;
        internal readonly Dictionary<string, int> Baselines;
        internal readonly HashSet<string> Claimed;
        public int TotalReward { get; private set; }

        public QuestState()
            : this(new Dictionary<string, int>(StringComparer.Ordinal), new Dictionary<string, int>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal), 0) { }

        internal QuestState(Dictionary<string, int> facts, Dictionary<string, int> baselines, HashSet<string> claimed, int totalReward)
        {
            Facts = facts; Baselines = baselines; Claimed = claimed; TotalReward = totalReward;
        }

        public int GetFactCount(string factKey)
        {
            int count;
            return factKey != null && Facts.TryGetValue(factKey, out count) ? count : 0;
        }

        public bool IsAccepted(string questId) { return questId != null && Baselines.ContainsKey(questId); }
        public bool IsClaimed(string questId) { return questId != null && Claimed.Contains(questId); }
    }

    public sealed class QuestResult
    {
        public QuestStatus Status { get; private set; }
        public QuestState State { get; private set; }
        public int GrantedReward { get; private set; }

        public QuestResult(QuestStatus status, QuestState state, int grantedReward)
        {
            Status = status; State = state; GrantedReward = grantedReward;
        }
    }

    public static class QuestFacts
    {
        public static QuestResult RecordFact(QuestState state, string factKey, int delta)
        {
            if (state == null || string.IsNullOrWhiteSpace(factKey) || delta <= 0) return new QuestResult(QuestStatus.InvalidInput, state, 0);
            int current = state.GetFactCount(factKey);
            if (current > int.MaxValue - delta) return new QuestResult(QuestStatus.Overflow, state, 0);
            Dictionary<string, int> nextFacts = new Dictionary<string, int>(state.Facts, StringComparer.Ordinal);
            nextFacts[factKey] = current + delta;
            return new QuestResult(QuestStatus.Ok, new QuestState(nextFacts, state.Baselines, state.Claimed, state.TotalReward), 0);
        }

        public static QuestResult AcceptQuest(QuestState state, QuestSpec spec)
        {
            if (!IsValid(state, spec)) return new QuestResult(QuestStatus.InvalidInput, state, 0);
            if (state.IsClaimed(spec.QuestId)) return new QuestResult(QuestStatus.AlreadyClaimed, state, 0);
            if (state.IsAccepted(spec.QuestId)) return new QuestResult(QuestStatus.AlreadyAccepted, state, 0);
            Dictionary<string, int> nextBaselines = new Dictionary<string, int>(state.Baselines, StringComparer.Ordinal);
            nextBaselines[spec.QuestId] = spec.AllowPreCompletion ? 0 : state.GetFactCount(spec.FactKey);
            return new QuestResult(QuestStatus.Ok, new QuestState(state.Facts, nextBaselines, state.Claimed, state.TotalReward), 0);
        }

        public static QuestResult ClaimReward(QuestState state, QuestSpec spec)
        {
            if (!IsValid(state, spec)) return new QuestResult(QuestStatus.InvalidInput, state, 0);
            if (state.IsClaimed(spec.QuestId)) return new QuestResult(QuestStatus.AlreadyClaimed, state, 0);
            int baseline;
            int current = state.GetFactCount(spec.FactKey);
            int progress;
            if (state.Baselines.TryGetValue(spec.QuestId, out baseline)) progress = current - baseline;
            else if (spec.AllowPreCompletion) progress = current;
            else return new QuestResult(QuestStatus.NotAccepted, state, 0);
            if (progress < spec.RequiredCount) return new QuestResult(QuestStatus.NotCompleted, state, 0);
            if (state.TotalReward > int.MaxValue - spec.RewardAmount) return new QuestResult(QuestStatus.Overflow, state, 0);
            HashSet<string> nextClaimed = new HashSet<string>(state.Claimed, StringComparer.Ordinal);
            nextClaimed.Add(spec.QuestId);
            return new QuestResult(QuestStatus.Ok, new QuestState(state.Facts, state.Baselines, nextClaimed, state.TotalReward + spec.RewardAmount), spec.RewardAmount);
        }

        private static bool IsValid(QuestState state, QuestSpec spec)
        {
            return state != null && spec != null && !string.IsNullOrWhiteSpace(spec.QuestId)
                && !string.IsNullOrWhiteSpace(spec.FactKey) && spec.RequiredCount > 0 && spec.RewardAmount >= 0;
        }
    }
}
