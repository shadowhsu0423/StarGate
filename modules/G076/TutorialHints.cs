using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G076
{
    public sealed class HintRule
    {
        public string Id { get; private set; }
        public string TriggerAction { get; private set; }
        public int MinActionCount { get; private set; }
        public long CooldownTicks { get; private set; }
        public string TextKey { get; private set; }
        public HintRule(string id, string triggerAction, int minActionCount, long cooldownTicks, string textKey) { Id = id; TriggerAction = triggerAction; MinActionCount = minActionCount; CooldownTicks = cooldownTicks; TextKey = textKey; }
        public bool IsValid() { return !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(TriggerAction) && !string.IsNullOrWhiteSpace(TextKey) && MinActionCount >= 1 && CooldownTicks >= 0L; }
    }

    public sealed class TutorialHintState
    {
        private readonly Dictionary<string, int> _counts;
        private readonly HashSet<string> _dismissed;
        public bool Enabled { get; private set; }
        public long LastTick { get; private set; }
        public long LastShownTick { get; private set; }
        public int DismissedCount { get { return _dismissed.Count; } }
        internal TutorialHintState(bool enabled, long lastTick, long lastShownTick, Dictionary<string, int> counts, HashSet<string> dismissed) { Enabled = enabled; LastTick = lastTick; LastShownTick = lastShownTick; _counts = counts; _dismissed = dismissed; }
        public static TutorialHintState Create(bool enabled) { return new TutorialHintState(enabled, 0L, -1L, new Dictionary<string, int>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal)); }
        public int GetActionCount(string actionKey) { int c; return actionKey != null && _counts.TryGetValue(actionKey, out c) ? c : 0; }
        public bool IsDismissed(string hintId) { return hintId != null && _dismissed.Contains(hintId); }
        internal Dictionary<string, int> CloneCounts() { return new Dictionary<string, int>(_counts, StringComparer.Ordinal); }
        internal HashSet<string> CloneDismissed() { return new HashSet<string>(_dismissed, StringComparer.Ordinal); }
    }

    public sealed class HintStepResult
    {
        public bool Ok { get; private set; }
        public string ErrorKey { get; private set; }
        public TutorialHintState State { get; private set; }
        public string ShownHintId { get; private set; }
        public string TextKey { get; private set; }
        internal HintStepResult(bool ok, string errorKey, TutorialHintState state, string shownHintId, string textKey) { Ok = ok; ErrorKey = errorKey; State = state; ShownHintId = shownHintId; TextKey = textKey; }
    }

    public static class TutorialHintEngine
    {
        public static HintStepResult SetEnabled(TutorialHintState state, bool enabled)
        {
            if (state == null) return new HintStepResult(false, "err.null_state", null, null, null);
            if (state.Enabled == enabled) return new HintStepResult(true, null, state, null, null);
            return new HintStepResult(true, null, new TutorialHintState(enabled, state.LastTick, state.LastShownTick, state.CloneCounts(), state.CloneDismissed()), null, null);
        }

        public static HintStepResult Dismiss(TutorialHintState state, string hintId)
        {
            if (state == null) return new HintStepResult(false, "err.null_state", null, null, null);
            if (string.IsNullOrWhiteSpace(hintId)) return new HintStepResult(false, "err.invalid_key", state, null, null);
            if (state.IsDismissed(hintId)) return new HintStepResult(true, null, state, null, null);
            HashSet<string> dismissed = state.CloneDismissed();
            dismissed.Add(hintId);
            return new HintStepResult(true, null, new TutorialHintState(state.Enabled, state.LastTick, state.LastShownTick, state.CloneCounts(), dismissed), null, null);
        }

        public static HintStepResult RecordAction(TutorialHintState state, HintRule[] rules, string actionKey, long nowTick, int countDelta = 1)
        {
            if (state == null) return new HintStepResult(false, "err.null_state", null, null, null);
            if (rules == null) return new HintStepResult(false, "err.invalid_rules", state, null, null);
            if (string.IsNullOrWhiteSpace(actionKey)) return new HintStepResult(false, "err.invalid_key", state, null, null);
            if (nowTick < 0L) return new HintStepResult(false, "err.negative_tick", state, null, null);
            if (nowTick < state.LastTick) return new HintStepResult(false, "err.tick_regression", state, null, null);
            if (countDelta <= 0) return new HintStepResult(false, "err.invalid_delta", state, null, null);
            for (int i = 0; i < rules.Length; i++)
                if (rules[i] == null || !rules[i].IsValid()) return new HintStepResult(false, "err.invalid_rules", state, null, null);
            Dictionary<string, int> counts = state.CloneCounts();
            int current = state.GetActionCount(actionKey);
            int nextCount = countDelta > (int.MaxValue - current) ? int.MaxValue : current + countDelta;
            counts[actionKey] = nextCount;
            HashSet<string> dismissed = state.CloneDismissed();
            long nextShownTick = state.LastShownTick;
            string shownId = null;
            string textKey = null;
            if (state.Enabled)
            {
                for (int i = 0; i < rules.Length; i++)
                {
                    HintRule r = rules[i];
                    if (string.Equals(r.TriggerAction, actionKey, StringComparison.Ordinal) && nextCount >= r.MinActionCount
                        && !dismissed.Contains(r.Id) && (state.LastShownTick < 0L || (nowTick - state.LastShownTick) >= r.CooldownTicks))
                    {
                        shownId = r.Id; textKey = r.TextKey; dismissed.Add(r.Id); nextShownTick = nowTick; break;
                    }
                }
            }
            return new HintStepResult(true, null, new TutorialHintState(state.Enabled, nowTick, nextShownTick, counts, dismissed), shownId, textKey);
        }
    }
}
