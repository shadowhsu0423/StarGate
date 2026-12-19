using System;

namespace StarGate.Proposals.Durability
{
    public static class DurabilityTests
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        public static int Main()
        {
            DurabilityConfig cfg = new DurabilityConfig(1000, 500);

            // 1. 歸零永久消失與不得復活
            DurabilityResult r = DurabilityRules.Create(cfg, 100, 2, false, false, 0, true);
            Check(r.Success && r.State.Current == 100, "CreateValid");
            r = DurabilityRules.ApplyDamage(cfg, r.State, 100);
            Check(r.Success && r.State.IsDestroyed && r.State.Current == 0 && !r.State.IsEquipped && r.AppliedDelta == 100, "ZeroDestroys");
            DurabilityResult revive = DurabilityRules.Repair(cfg, r.State, 50);
            Check(!revive.Success && revive.Error == DurabilityError.AlreadyDestroyed && revive.State.IsDestroyed && revive.State.Current == 0, "NoRevive");
            DurabilityResult hitDead = DurabilityRules.ApplyDamage(cfg, r.State, 10);
            Check(!hitDead.Success && hitDead.Error == DurabilityError.AlreadyDestroyed, "DamageDestroyedFails");

            // 2. 超額傷害
            DurabilityState s2 = DurabilityRules.Create(cfg, 40, 1, false, false, 0, true).State;
            r = DurabilityRules.ApplyDamage(cfg, s2, 200);
            Check(r.Success && r.State.IsDestroyed && r.State.Current == 0 && r.AppliedDelta == 40, "ExcessDamageDestroys");

            // 3. 重複維修、上限與失敗不部分提交
            DurabilityState s3 = DurabilityRules.Create(cfg, 100, 2, false, false, 0, true).State;
            s3 = DurabilityRules.ApplyDamage(cfg, s3, 60).State;
            r = DurabilityRules.Repair(cfg, s3, 30);
            Check(r.Success && r.State.Current == 70 && r.State.RepairCount == 1 && r.AppliedDelta == 30, "RepairFirst");
            r = DurabilityRules.Repair(cfg, r.State, 100);
            Check(r.Success && r.State.Current == 100 && r.State.RepairCount == 2 && r.AppliedDelta == 30, "RepairClampedToMax");
            DurabilityResult atMax = DurabilityRules.Repair(cfg, r.State, 10);
            Check(!atMax.Success && atMax.Error == DurabilityError.RepairLimitReached && atMax.State.RepairCount == 2, "RepairLimitReached");
            DurabilityState s3b = DurabilityRules.Create(cfg, 100, -1, false, false, 0, true).State;
            DurabilityResult full = DurabilityRules.Repair(cfg, s3b, 10);
            Check(!full.Success && full.Error == DurabilityError.AlreadyAtMax && full.State.RepairCount == 0, "AlreadyAtMaxNoCommit");

            // 4. 不壞優先於自動卸下
            DurabilityState unb = DurabilityRules.Create(cfg, 50, 0, true, true, 10, true).State;
            r = DurabilityRules.ApplyDamage(cfg, unb, 400);
            Check(r.Success && r.State.Current == 50 && r.State.IsEquipped && r.State.Status == DurabilityStatus.Active && r.AppliedDelta == 0, "UnbreakableBeatsAutoUnequip");

            // 5. 自動卸下優先於歸零，卸下後再受損則歸零
            DurabilityState au = DurabilityRules.Create(cfg, 50, 1, false, true, 10, true).State;
            r = DurabilityRules.ApplyDamage(cfg, au, 200);
            Check(r.Success && r.State.Current == 10 && !r.State.IsEquipped && r.State.Status == DurabilityStatus.AutoUnequipped && r.AppliedDelta == 40, "AutoUnequipSaves");
            r = DurabilityRules.ApplyDamage(cfg, r.State, 10);
            Check(r.Success && r.State.IsDestroyed && r.State.Current == 0, "DamageAfterUnequipDestroys");

            // 6. 邊界輸入不部分提交
            DurabilityResult badCreate = DurabilityRules.Create(cfg, 1001, 1, false, false, 0, true);
            Check(!badCreate.Success && badCreate.Error == DurabilityError.InvalidInput, "CreateOverLimitFails");
            DurabilityResult badDmg = DurabilityRules.ApplyDamage(cfg, s3b, 501);
            Check(!badDmg.Success && badDmg.Error == DurabilityError.InvalidInput && badDmg.State.Current == 100, "DamageOverBoundNoCommit");
            DurabilityResult zeroDmg = DurabilityRules.ApplyDamage(cfg, s3b, 0);
            Check(!zeroDmg.Success && zeroDmg.Error == DurabilityError.InvalidInput && zeroDmg.State.Current == 100, "ZeroDamageNoCommit");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
