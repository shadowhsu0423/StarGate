using System;

namespace StarGate.Proposals.G049
{
    public static class BedClaimTests
    {
        private static int _fails;
        private static void Check(bool cond, string name) { if (!cond) { _fails++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            GridPos origin = new GridPos(0, 1, 0);
            bool threw = false;
            try { new BedClaimMachine(new BedClaimConfig(0, 2, 1, origin)); } catch (ArgumentException) { threw = true; }
            Check(threw, "invalid_config");
            BedClaimMachine m = new BedClaimMachine(new BedClaimConfig(32, 2, 1, origin));
            GridPos p1 = new GridPos(10, 4, 10), p2 = new GridPos(40, 4, 40), edge = new GridPos(int.MaxValue, int.MaxValue, int.MaxValue);
            Check(m.RegisterBed("", p1) == ClaimError.InvalidInput, "empty_bed_id");
            Check(m.RegisterBed("bed.a", p1) == ClaimError.None && m.RegisterBed("bed.a", p1) == ClaimError.None, "dup_register_ok");
            Check(m.RegisterBed("bed.a", p2) == ClaimError.BedConflict, "register_conflict");
            Check(m.ClaimBed("u1", "bed.a") == ClaimError.None && m.ClaimBed("u1", "bed.a") == ClaimError.None, "claim_and_dup");
            Check(m.RegisterBed("bed.b", p2) == ClaimError.None && m.ClaimBed("u2", "bed.b") == ClaimError.None, "second_bed");
            Check(m.ClaimBed("u1", "bed.b") == ClaimError.BedOccupied && m.ClaimBed("u1", "bed.missing") == ClaimError.BedNotFound, "claim_errors");
            BedRecord rec;
            Check(m.TryGetBoundBed("u1", out rec) && rec.BedId == "bed.a", "no_partial_write_on_error");
            RespawnResult r1 = m.ResolveRespawn("u1", g => g.SameAs(p1));
            Check(r1.Ok && r1.Source == RespawnSource.BoundBed && r1.Pos.SameAs(p1), "normal_bound_respawn");
            RespawnResult rBlk = m.ResolveRespawn("u1", g => g.SameAs(new GridPos(11, 4, 10)));
            Check(rBlk.Ok && rBlk.Source == RespawnSource.NearbyFallback && rBlk.ReasonKey == "respawn.fallback.bed_blocked", "blocked_bed_fallback");
            Check(m.DestroyBed("bed.a") == ClaimError.None && m.DestroyBed("bed.a") == ClaimError.None, "destroy_and_dup");
            Check(!m.TryGetBoundBed("u1", out rec) && m.ClaimBed("u1", "bed.a") == ClaimError.BedBroken, "broken_bed_rejected");
            RespawnResult rBrk = m.ResolveRespawn("u1", g => g.SameAs(new GridPos(10, 5, 11)));
            Check(rBrk.Ok && rBrk.Source == RespawnSource.NearbyFallback && rBrk.ReasonKey == "respawn.fallback.bed_broken", "broken_nearby_fallback");
            RespawnResult rOrg = m.ResolveRespawn("u1", g => g.SameAs(origin));
            Check(rOrg.Ok && rOrg.Source == RespawnSource.WorldOrigin && rOrg.Pos.SameAs(origin), "broken_origin_fallback");
            RespawnResult rNone = m.ResolveRespawn("u1", g => false);
            Check(!rNone.Ok && rNone.Source == RespawnSource.None && rNone.ReasonKey == "respawn.error.no_safe_spot", "no_safe_spot");
            Check(m.RegisterBed("bed.c", edge) == ClaimError.None && m.ClaimBed("u1", "bed.c") == ClaimError.None, "recovery_rebind");
            GridPos ovf;
            Check(!GridPos.TryOffset(edge, 1, 0, 0, out ovf), "no_int_overflow");
            RespawnResult rEdge = m.ResolveRespawn("u1", g => g.SameAs(new GridPos(int.MaxValue - 1, int.MaxValue, int.MaxValue)));
            Check(rEdge.Ok && rEdge.Source == RespawnSource.NearbyFallback, "edge_fallback_no_overflow");
            return _fails == 0 ? 0 : 1;
        }
    }
}
