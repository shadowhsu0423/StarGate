using System;
using System.Collections.Generic;
using StarGate.Proposals.RecoveryLedger;

namespace StarGate.Proposals.RecoveryLedger.Tests
{
    public static class RecoveryLedgerTests
    {
        private static int _failures;

        private static void Assert(bool cond, string name)
        {
            if (!cond) { _failures++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            RecoveryConfig cfg = new RecoveryConfig { MaxTombstones = 4, MaxIdLength = 16, MaxItemsPerTombstone = 8, MaxRequestHistory = 8 };
            RecoveryLedger ledger = new RecoveryLedger(cfg);
            Assert(ledger.RegisterTombstone("t1", "p1", 3), "register t1");
            Assert(!ledger.RegisterTombstone("t1", "p1", 3), "duplicate tombstone");
            Assert(!ledger.RegisterTombstone("t_too_long_id_12345", "p1", 1), "id length bound");
            Assert(!ledger.RegisterTombstone("t2", "p1", 9), "item count bound");

            int g;
            Assert(ledger.TryClaim("t1", "p2", "r_wrong", 5, null, out g) == ClaimStatus.WrongOwner && g == 0, "wrong owner");
            Assert(ledger.TryClaim("t1", "p1", "r_neg", -1, null, out g) == ClaimStatus.InvalidInput && g == 0, "negative slots");
            Assert(ledger.TryClaim("t1", "p1", "r_small", 2, null, out g) == ClaimStatus.InsufficientCapacity && g == 0, "insufficient slots");
            Assert(ledger.TryClaim("t1", "p1", "r_cb_fail", 5, delegate(int n) { return false; }, out g) == ClaimStatus.InsufficientCapacity && g == 0, "commit false reverts");
            Assert(ledger.TryClaim("t1", "p1", "r_cb_throw", 5, delegate(int n) { throw new InvalidOperationException(); }, out g) == ClaimStatus.InsufficientCapacity && g == 0, "commit throw reverts");

            int totalGranted = 0;
            ClaimStatus concurrentStatus = ClaimStatus.Granted;
            int concurrentGranted = -1;
            ClaimStatus s1 = ledger.TryClaim("t1", "p1", "r_ok", 5, delegate(int n)
            {
                concurrentStatus = ledger.TryClaim("t1", "p1", "r_race", 5, null, out concurrentGranted);
                totalGranted += n;
                return true;
            }, out g);
            Assert(s1 == ClaimStatus.Granted && g == 3 && totalGranted == 3, "grant after failures");
            Assert(concurrentStatus == ClaimStatus.Busy && concurrentGranted == 0, "concurrent second request busy");
            Assert(ledger.TryClaim("t1", "p1", "r_ok", 5, null, out g) == ClaimStatus.DuplicateRequest && g == 0, "resend dedup");
            Assert(ledger.TryClaim("t1", "p1", "r_new", 5, null, out g) == ClaimStatus.AlreadyClaimed && g == 0, "already claimed");

            List<TombstoneSnapshot> snaps = ledger.ExportSnapshots();
            RecoveryLedger reloaded = new RecoveryLedger(cfg);
            Assert(reloaded.LoadSnapshots(snaps), "reload snapshots");
            Assert(reloaded.TryClaim("t1", "p1", "r_ok", 5, null, out g) == ClaimStatus.DuplicateRequest && g == 0, "reload dedup");
            Assert(reloaded.TryClaim("t1", "p1", "r_after", 5, null, out g) == ClaimStatus.AlreadyClaimed && g == 0, "reload claimed");
            Assert(!reloaded.LoadSnapshots(new List<TombstoneSnapshot> { new TombstoneSnapshot { TombstoneId = "", OwnerId = "p1", ItemCount = 1 } }), "invalid snapshot rejected");
            Assert(reloaded.TryClaim("t1", "p1", "r_after2", 5, null, out g) == ClaimStatus.AlreadyClaimed, "state preserved after bad load");

            if (_failures > 0) return 1;
            Console.WriteLine("PASS");
            return 0;
        }
    }
}
