using System;

namespace StarGate.Proposals.G076
{
    public static class TutorialHintsTests
    {
        private static int _failures;
        private static void Check(bool cond, string name) { if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            HintRule[] rules = new HintRule[]
            {
                new HintRule("hint.batch_craft", "action.craft", 2, 10L, "ui.hint.batch_craft"),
                new HintRule("hint.death_bag", "action.player_death", 1, 10L, "ui.hint.death_bag"),
                new HintRule("hint.tool_break", "action.tool_break", 1, 0L, "ui.hint.tool_break")
            };
            TutorialHintState s = TutorialHintState.Create(true);
            HintStepResult r = TutorialHintEngine.RecordAction(s, rules, "action.craft", 0L);
            Check(r.Ok && r.ShownHintId == null && r.State.GetActionCount("action.craft") == 1, "action_first_wait");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.craft", 5L);
            Check(r.Ok && r.ShownHintId == "hint.batch_craft" && r.TextKey == "ui.hint.batch_craft", "action_first_fire");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.craft", 6L);
            Check(r.Ok && r.ShownHintId == null && r.State.GetActionCount("action.craft") == 3, "duplicate_no_refire");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.player_death", 14L);
            Check(r.Ok && r.ShownHintId == null, "cooldown_before_boundary");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.player_death", 15L);
            Check(r.Ok && r.ShownHintId == "hint.death_bag", "cooldown_at_boundary");
            r = TutorialHintEngine.SetEnabled(r.State, false);
            Check(r.Ok && !r.State.Enabled, "free_disable");
            HintStepResult dupOff = TutorialHintEngine.SetEnabled(r.State, false);
            Check(dupOff.Ok && object.ReferenceEquals(dupOff.State, r.State), "duplicate_disable_idempotent");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.tool_break", 20L);
            Check(r.Ok && r.ShownHintId == null && !r.State.IsDismissed("hint.tool_break"), "disabled_suppresses_hint");
            r = TutorialHintEngine.SetEnabled(r.State, true);
            r = TutorialHintEngine.Dismiss(r.State, "hint.tool_break");
            int dismissedCount = r.State.DismissedCount;
            HintStepResult dupDis = TutorialHintEngine.Dismiss(r.State, "hint.tool_break");
            Check(dupDis.Ok && dupDis.State.DismissedCount == dismissedCount, "duplicate_dismiss_idempotent");
            r = TutorialHintEngine.RecordAction(r.State, rules, "action.tool_break", 25L);
            Check(r.Ok && r.ShownHintId == null, "dismissed_stays_silent");
            TutorialHintState beforeErr = r.State;
            HintRule[] badRules = new HintRule[] { rules[0], new HintRule("hint.bad", "action.x", 0, 0L, "ui.bad") };
            HintStepResult badRes = TutorialHintEngine.RecordAction(beforeErr, badRules, "action.craft", 30L);
            Check(!badRes.Ok && badRes.ErrorKey == "err.invalid_rules" && object.ReferenceEquals(badRes.State, beforeErr), "reject_bad_rule");
            Check(!TutorialHintEngine.RecordAction(beforeErr, rules, " ", 30L).Ok, "reject_blank_action");
            Check(!TutorialHintEngine.RecordAction(beforeErr, rules, "action.craft", -1L).Ok, "reject_negative_tick");
            Check(!TutorialHintEngine.RecordAction(beforeErr, rules, "action.craft", 24L).Ok, "reject_tick_regression");
            Check(!TutorialHintEngine.RecordAction(beforeErr, rules, "action.craft", 30L, 0).Ok, "reject_zero_delta");
            Check(!TutorialHintEngine.RecordAction(null, rules, "action.craft", 30L).Ok, "reject_null_state");
            Check(beforeErr.LastTick == 25L && beforeErr.GetActionCount("action.craft") == 3, "no_partial_write");
            r = TutorialHintEngine.RecordAction(beforeErr, rules, "action.craft", long.MaxValue, int.MaxValue);
            Check(r.Ok && r.State.GetActionCount("action.craft") == int.MaxValue && r.State.LastTick == long.MaxValue, "overflow_saturates_and_recovers");
            HintRule[] maxCd = new HintRule[] { new HintRule("hint.a", "action.a", 1, 0L, "ui.a"), new HintRule("hint.b", "action.b", 1, long.MaxValue, "ui.b") };
            HintStepResult m = TutorialHintEngine.RecordAction(TutorialHintState.Create(true), maxCd, "action.a", 0L);
            m = TutorialHintEngine.RecordAction(m.State, maxCd, "action.b", long.MaxValue);
            Check(m.Ok && m.ShownHintId == "hint.b", "max_tick_cooldown_no_overflow");
            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
