using System;

namespace StarGate.Proposals.G062
{
    public static class QuestFactsTests
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            if (!condition) { _failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            QuestSpec preSpec = new QuestSpec("quest.ore_pre", "fact.ore", 3, 50, true);
            QuestSpec strictSpec = new QuestSpec("quest.ore_strict", "fact.ore", 2, 40, false);
            QuestSpec zeroSpec = new QuestSpec("quest.zero", "fact.ore", 1, 0, true);

            // 1. Pre-completion direct claim & duplicate claim / accept protection
            QuestState s = new QuestState();
            QuestResult r = QuestFacts.RecordFact(s, "fact.ore", 2);
            Check(r.Status == QuestStatus.Ok && r.State.GetFactCount("fact.ore") == 2, "record_partial");
            QuestResult early = QuestFacts.ClaimReward(r.State, preSpec);
            Check(early.Status == QuestStatus.NotCompleted && ReferenceEquals(early.State, r.State), "pre_not_ready");
            s = QuestFacts.RecordFact(r.State, "fact.ore", 1).State;
            QuestResult claimed = QuestFacts.ClaimReward(s, preSpec);
            Check(claimed.Status == QuestStatus.Ok && claimed.GrantedReward == 50 && claimed.State.TotalReward == 50, "pre_direct_claim");
            QuestResult dupClaim = QuestFacts.ClaimReward(claimed.State, preSpec);
            Check(dupClaim.Status == QuestStatus.AlreadyClaimed && dupClaim.GrantedReward == 0 && ReferenceEquals(dupClaim.State, claimed.State), "dup_claim");
            QuestResult lateAccept = QuestFacts.AcceptQuest(claimed.State, preSpec);
            Check(lateAccept.Status == QuestStatus.AlreadyClaimed && ReferenceEquals(lateAccept.State, claimed.State), "accept_after_claim");

            // 2. Strict quest (AllowPreCompletion=false), duplicate accept & recovery
            QuestResult unaccepted = QuestFacts.ClaimReward(claimed.State, strictSpec);
            Check(unaccepted.Status == QuestStatus.NotAccepted && ReferenceEquals(unaccepted.State, claimed.State), "strict_unaccepted");
            QuestResult acc = QuestFacts.AcceptQuest(claimed.State, strictSpec);
            Check(acc.Status == QuestStatus.Ok && acc.State.IsAccepted(strictSpec.QuestId), "strict_accept");
            QuestResult dupAcc = QuestFacts.AcceptQuest(acc.State, strictSpec);
            Check(dupAcc.Status == QuestStatus.AlreadyAccepted && ReferenceEquals(dupAcc.State, acc.State), "dup_accept");
            Check(QuestFacts.ClaimReward(acc.State, strictSpec).Status == QuestStatus.NotCompleted, "strict_ignores_prior");
            s = QuestFacts.RecordFact(acc.State, "fact.ore", 2).State;
            QuestResult strictClaim = QuestFacts.ClaimReward(s, strictSpec);
            Check(strictClaim.Status == QuestStatus.Ok && strictClaim.GrantedReward == 40 && strictClaim.State.TotalReward == 90, "strict_claim_ok");

            // 3. Invalid inputs, pre-done then accept + zero reward & recovery
            Check(QuestFacts.RecordFact(null, "fact.ore", 1).Status == QuestStatus.InvalidInput, "null_state");
            Check(QuestFacts.RecordFact(strictClaim.State, " ", 1).Status == QuestStatus.InvalidInput, "blank_fact");
            Check(QuestFacts.RecordFact(strictClaim.State, "fact.ore", 0).Status == QuestStatus.InvalidInput, "non_positive_delta");
            Check(QuestFacts.AcceptQuest(strictClaim.State, new QuestSpec("", "fact.ore", 1, 1, true)).Status == QuestStatus.InvalidInput, "invalid_spec");
            QuestResult preAcc = QuestFacts.AcceptQuest(strictClaim.State, zeroSpec);
            QuestResult zeroClaim = QuestFacts.ClaimReward(preAcc.State, zeroSpec);
            Check(preAcc.Status == QuestStatus.Ok && zeroClaim.Status == QuestStatus.Ok && zeroClaim.GrantedReward == 0 && zeroClaim.State.IsClaimed(zeroSpec.QuestId), "pre_accept_zero_claim");

            // 4. Overflow guards (no wraparound, no partial write) & recovery
            QuestState maxFact = QuestFacts.RecordFact(new QuestState(), "fact.max", int.MaxValue).State;
            QuestResult factOv = QuestFacts.RecordFact(maxFact, "fact.max", 1);
            Check(factOv.Status == QuestStatus.Overflow && ReferenceEquals(factOv.State, maxFact) && factOv.State.GetFactCount("fact.max") == int.MaxValue, "fact_overflow");
            QuestSpec maxRew = new QuestSpec("quest.max", "fact.max", 1, int.MaxValue, true);
            QuestSpec extraRew = new QuestSpec("quest.extra", "fact.max", 1, 1, true);
            QuestState atMaxRew = QuestFacts.ClaimReward(maxFact, maxRew).State;
            QuestResult rewOv = QuestFacts.ClaimReward(atMaxRew, extraRew);
            Check(rewOv.Status == QuestStatus.Overflow && !rewOv.State.IsClaimed(extraRew.QuestId) && ReferenceEquals(rewOv.State, atMaxRew), "reward_overflow_no_partial_write");
            QuestResult recover = QuestFacts.ClaimReward(atMaxRew, new QuestSpec("quest.recover", "fact.max", 1, 0, true));
            Check(recover.Status == QuestStatus.Ok && recover.State.IsClaimed("quest.recover"), "recover_after_overflow");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
