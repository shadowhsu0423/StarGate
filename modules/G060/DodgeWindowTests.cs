using System;

namespace StarGate.Proposals.G060
{
    public static class DodgeWindowTests
    {
        private static int failed;
        private static void Check(bool condition, string name)
        {
            if (!condition) { failed++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            DodgeConfig cfg = new DodgeConfig(100, 30, 150, 300, 400, true);
            DodgeState s, n, s2;
            DodgeStatus ds;
            HitOutcome ho;

            Check(DodgeWindow.TryCreateState(cfg, out s) && s.Stamina == 100, "create");
            Check(DodgeWindow.TryStartDodge(s, cfg, 1, out s) == DodgeStatus.Ok && s.Stamina == 70 && s.IsInvulnerable, "start");
            Check(DodgeWindow.ResolveStep(s, cfg, false, 0, true, 10, out s, out ds, out ho) == DodgeStatus.Ok && ho == HitOutcome.Evaded, "evade");
            Check(DodgeWindow.ResolveStep(s, cfg, false, 0, true, 10, out n, out ds, out ho) == DodgeStatus.Ok && ho == HitOutcome.IgnoredDuplicate && n.Equals(s), "dup_hit");
            Check(DodgeWindow.TryStartDodge(s, cfg, 1, out n) == DodgeStatus.DuplicateInput && n.Equals(s), "dup_input");
            Check(DodgeWindow.TryStartDodge(s, cfg, 2, out n) == DodgeStatus.AlreadyActive && n.Equals(s), "already_active");
            Check(DodgeWindow.TryAdvance(s, cfg, 150, 0, out s) == DodgeStatus.Ok && !s.IsInvulnerable && s.IsActive, "recovery");
            Check(DodgeWindow.ResolveStep(s, cfg, false, 0, true, 11, out s, out ds, out ho) == DodgeStatus.Ok && ho == HitOutcome.Landed, "hit_recovery");
            Check(DodgeWindow.TryAdvance(s, cfg, 150, 0, out s) == DodgeStatus.Ok && !s.IsActive && s.IsOnCooldown && s.CooldownRemainingMs == 400, "enter_cd");
            Check(DodgeWindow.TryStartDodge(s, cfg, 2, out n) == DodgeStatus.OnCooldown && n.Equals(s), "on_cd");
            Check(DodgeWindow.TryAdvance(s, cfg, 400, 10, out s) == DodgeStatus.Ok && !s.IsOnCooldown && s.Stamina == 80, "cd_done");

            DodgeWindow.TryCreateState(cfg, out s2);
            Check(DodgeWindow.ResolveStep(s2, cfg, true, 3, true, 12, out n, out ds, out ho) == DodgeStatus.Ok && ds == DodgeStatus.Ok && ho == HitOutcome.Evaded, "order_dodge_first");
            DodgeConfig hitFirst = new DodgeConfig(100, 30, 150, 300, 400, false);
            Check(DodgeWindow.ResolveStep(s2, hitFirst, true, 3, true, 12, out n, out ds, out ho) == DodgeStatus.Ok && ds == DodgeStatus.Ok && ho == HitOutcome.Landed, "order_hit_first");

            DodgeState low = new DodgeState(30, 0, 0, 0, 0, 0);
            Check(DodgeWindow.TryStartDodge(low, cfg, 4, out n) == DodgeStatus.Ok && n.Stamina == 0, "exact_stamina");
            DodgeState tooLow = new DodgeState(29, 0, 0, 0, 0, 0);
            Check(DodgeWindow.TryStartDodge(tooLow, cfg, 5, out n) == DodgeStatus.InsufficientStamina && n.Equals(tooLow), "low_stamina");

            DodgeConfig noInv = new DodgeConfig(int.MaxValue, 1, 0, 100, 50, true);
            DodgeWindow.TryCreateState(noInv, out n);
            Check(DodgeWindow.ResolveStep(n, noInv, true, 6, true, 13, out n, out ds, out ho) == DodgeStatus.Ok && ho == HitOutcome.Landed, "zero_invuln");
            Check(DodgeWindow.TryAdvance(n, noInv, int.MaxValue, int.MaxValue, out n) == DodgeStatus.Ok && n.Stamina == int.MaxValue && !n.IsActive && !n.IsOnCooldown, "overflow");

            DodgeConfig badCfg = new DodgeConfig(0, 10, 50, 100, 0, true);
            Check(!DodgeWindow.TryCreateState(badCfg, out n), "bad_cfg_create");
            Check(DodgeWindow.TryStartDodge(s, badCfg, 7, out n) == DodgeStatus.InvalidConfig && n.Equals(s), "bad_cfg_start");
            Check(DodgeWindow.TryAdvance(s, cfg, -1, 5, out n) == DodgeStatus.InvalidInput && n.Equals(s), "neg_dt");
            Check(DodgeWindow.ResolveStep(s, cfg, true, 8, true, 0, out n, out ds, out ho) == DodgeStatus.InvalidInput && n.Equals(s), "no_partial_write");
            DodgeState badState = new DodgeState(-1, 0, 0, 0, 0, 0);
            Check(DodgeWindow.TryStartDodge(badState, cfg, 9, out n) == DodgeStatus.InvalidState && n.Equals(badState), "bad_state");
            Check(DodgeWindow.TryStartDodge(s, cfg, 8, out s) == DodgeStatus.Ok && s.Stamina == 50, "recover_after_err");

            Console.WriteLine(failed == 0 ? "ALL PASSED" : "FAILED: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
