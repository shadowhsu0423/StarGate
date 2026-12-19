using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G071
{
    public static class DepotReserveTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); } }
        private static Dictionary<string, int> Bag(string k1, int v1) { return new Dictionary<string, int> { { k1, v1 } }; }
        private static Dictionary<string, int> Bag(string k1, int v1, string k2, int v2) { return new Dictionary<string, int> { { k1, v1 }, { k2, v2 } }; }

        public static int Main()
        {
            var cfg = new DepotConfig(20, 2);
            DepotState s = DepotReserve.AddStock(DepotReserve.AddStock(new DepotState(), "item.ore", 10).State, "item.plate", 4).State;

            // Normal reserve + commit at expiresAt - 1 + duplicate commit
            DepotResult r = DepotReserve.TryReserve(s, cfg, "r0", "line.a", Bag("item.ore", 2, "item.plate", 1), 0, 10);
            Check(r.Ok && r.State.GetAvailable("item.ore") == 8 && r.State.GetAvailable("item.plate") == 3, "normal reserve");
            DepotResult c = DepotReserve.Commit(r.State, "r0", 9);
            Check(c.Ok && c.State.ActiveCount == 0 && c.State.GetAvailable("item.ore") == 8, "commit before expiry");
            Check(!DepotReserve.Commit(c.State, "r0", 9).Ok && DepotReserve.Commit(c.State, "r0", 9).Error == ReserveError.NotFound, "dup commit");

            // Contention, duplicate id, expired commit, and timeout auto-release
            DepotResult a1 = DepotReserve.TryReserve(s, cfg, "r1", "line.a", Bag("item.ore", 6), 10, 0);
            Check(a1.Ok && a1.State.GetAvailable("item.ore") == 4, "line.a reserve");
            Check(DepotReserve.TryReserve(a1.State, cfg, "r1", "line.a", Bag("item.ore", 1), 15, 0).Error == ReserveError.DuplicateId, "dup id");
            DepotResult bFail = DepotReserve.TryReserve(a1.State, cfg, "r2", "line.b", Bag("item.ore", 5), 29, 0);
            Check(!bFail.Ok && bFail.Error == ReserveError.InsufficientStock && bFail.State == a1.State, "contention blocked");
            DepotResult expCommit = DepotReserve.Commit(a1.State, "r1", 30);
            Check(!expCommit.Ok && expCommit.Error == ReserveError.Expired && expCommit.State == a1.State, "expired commit");
            DepotResult bOk = DepotReserve.TryReserve(a1.State, cfg, "r2", "line.b", Bag("item.ore", 5), 30, 0);
            Check(bOk.Ok && bOk.ReleasedCount == 1 && bOk.State.GetAvailable("item.ore") == 5 && bOk.State.ActiveCount == 1, "timeout release");

            // Atomic failure (no partial write) + recovery + capacity + release
            DepotResult part = DepotReserve.TryReserve(bOk.State, cfg, "r3", "line.c", Bag("item.ore", 3, "item.plate", 99), 31, 0);
            Check(!part.Ok && part.Error == ReserveError.InsufficientStock && part.State.GetAvailable("item.ore") == 5, "no partial write");
            DepotResult rec = DepotReserve.TryReserve(part.State, cfg, "r3", "line.c", Bag("item.ore", 3, "item.plate", 2), 31, 0);
            Check(rec.Ok && rec.State.GetAvailable("item.ore") == 2 && rec.State.GetAvailable("item.plate") == 2, "error recovery");
            Check(DepotReserve.TryReserve(rec.State, cfg, "r4", "line.d", Bag("item.ore", 1), 31, 0).Error == ReserveError.CapacityExceeded, "capacity");
            DepotResult rel = DepotReserve.Release(rec.State, "r3");
            Check(rel.Ok && rel.State.GetAvailable("item.ore") == 5 && DepotReserve.Release(rel.State, "r3").Error == ReserveError.NotFound, "release+dup");

            // Overflow and invalid input guards
            DepotState maxS = DepotReserve.AddStock(new DepotState(), "item.ore", int.MaxValue - 2).State;
            Check(DepotReserve.AddStock(maxS, "item.ore", 5).Error == ReserveError.Overflow, "add overflow");
            DepotState resS = DepotReserve.TryReserve(maxS, cfg, "ro", "line.a", Bag("item.ore", 5), 0, 10).State;
            DepotState refilled = DepotReserve.AddStock(resS, "item.ore", 6).State;
            Check(DepotReserve.Release(refilled, "ro").Error == ReserveError.Overflow && DepotReserve.Expire(refilled, 10).Error == ReserveError.Overflow, "return overflow");
            Check(DepotReserve.TryReserve(s, cfg, "rt", "line.a", Bag("item.ore", 1), long.MaxValue - 5, 10).Error == ReserveError.Overflow, "tick overflow");
            Check(DepotReserve.AddStock(s, "item.ore", 0).Error == ReserveError.InvalidInput && DepotReserve.Expire(s, -1).Error == ReserveError.InvalidInput, "invalid");

            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
