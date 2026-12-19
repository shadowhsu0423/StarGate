using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G057
{
    public static class SocketMoveTests
    {
        private static int failures;
        private static void Check(bool cond, string name) { if (!cond) { failures++; Console.WriteLine("FAIL: " + name); } }

        private static SocketState BuildBase(int version = 0)
        {
            SocketSpec[] specs = new SocketSpec[] {
                new SocketSpec("inv.bag", SocketKind.Inventory, 2),
                new SocketSpec("weapon.rifle", SocketKind.Weapon, 1),
                new SocketSpec("machine.smelter", SocketKind.Machine, 1),
                new SocketSpec("portal.north", SocketKind.Portal, 1)
            };
            Dictionary<string, string> cores = new Dictionary<string, string>();
            cores["core.a"] = "weapon.rifle"; cores["core.b"] = "machine.smelter"; cores["core.c"] = "portal.north";
            return SocketState.Create(specs, cores, version);
        }

        public static int Main()
        {
            SocketState s0 = BuildBase();
            string loc;
            MoveResult r1 = SocketMover.ApplyBatch(s0, "req.cycle", new MoveOp[] {
                new MoveOp("core.a", "machine.smelter"), new MoveOp("core.b", "portal.north"), new MoveOp("core.c", "weapon.rifle")
            });
            Check(r1.Status == MoveStatus.Ok && r1.Changed && r1.State.Version == 1 && r1.State.CoreCount == 3, "3-way cycle");
            Check(r1.State.TryGetCoreSocket("core.a", out loc) && loc == "machine.smelter", "core.a moved");
            Check(r1.State.TryGetCoreSocket("core.b", out loc) && loc == "portal.north", "core.b moved");
            Check(r1.State.TryGetCoreSocket("core.c", out loc) && loc == "weapon.rifle", "core.c moved");
            MoveResult dupReq = SocketMover.ApplyBatch(r1.State, "req.cycle", new MoveOp[] { new MoveOp("core.a", "inv.bag") });
            Check(dupReq.Status == MoveStatus.DuplicateRequest && dupReq.State == r1.State && !dupReq.Changed, "dup request");
            MoveResult dupCore = SocketMover.ApplyBatch(r1.State, "req.dc", new MoveOp[] { new MoveOp("core.a", "inv.bag"), new MoveOp("core.a", "portal.north") });
            Check(dupCore.Status == MoveStatus.DuplicateCore && dupCore.State == r1.State, "dup core");
            MoveResult partial = SocketMover.ApplyBatch(r1.State, "req.part", new MoveOp[] { new MoveOp("core.a", "inv.bag"), new MoveOp("core.b", "weapon.rifle") });
            Check(partial.Status == MoveStatus.TargetOccupied && partial.State == r1.State && r1.State.GetSocketLoad("inv.bag") == 0, "no partial write");
            MoveResult recover = SocketMover.ApplyBatch(partial.State, "req.rec", new MoveOp[] { new MoveOp("core.a", "inv.bag"), new MoveOp("core.b", "inv.bag") });
            Check(recover.Status == MoveStatus.Ok && recover.State.GetSocketLoad("inv.bag") == 2 && recover.State.Version == 2, "recover");
            MoveResult noop = SocketMover.ApplyBatch(recover.State, "req.noop", new MoveOp[] { new MoveOp("core.a", "inv.bag") });
            Check(noop.Status == MoveStatus.NoOp && !noop.Changed && noop.State == recover.State, "noop");
            Check(SocketMover.ApplyBatch(null, "req.n", new MoveOp[0]).Status == MoveStatus.InvalidInput, "null/empty");
            Check(SocketMover.ApplyBatch(s0, "req.mc", new MoveOp[] { new MoveOp("core.x", "inv.bag") }).Status == MoveStatus.CoreNotFound, "missing core");
            Check(SocketMover.ApplyBatch(s0, "req.ms", new MoveOp[] { new MoveOp("core.a", "portal.x") }).Status == MoveStatus.SocketNotFound, "missing socket");
            Check(SocketMover.ApplyBatch(BuildBase(int.MaxValue), "req.ov", new MoveOp[] { new MoveOp("core.a", "inv.bag") }).Status == MoveStatus.VersionOverflow, "overflow");
            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES=" + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
