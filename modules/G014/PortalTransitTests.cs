using System;

namespace StarGate.Proposals.PortalTransit
{
    internal static class PortalTransitTests
    {
        private static PortalTransitMachine MakeMachine(bool targetLoaded)
        {
            PortalTransitMachine m = new PortalTransitMachine(new PortalConfig(), 100, new Vec3i(1, 2, 3));
            m.RegisterPortal(new PortalEndpoint { Id = 1, LinkedId = 2, Pos = new Vec3i(0, 10, 0), ChunkLoaded = true, Intact = true });
            m.RegisterPortal(new PortalEndpoint { Id = 2, LinkedId = 1, Pos = new Vec3i(64, 20, 0), ChunkLoaded = targetLoaded, Intact = true });
            return m;
        }

        private static void Check(bool cond, string msg)
        {
            if (!cond) throw new Exception("FAIL: " + msg);
        }

        public static int Main()
        {
            try
            {
                PortalTransitMachine m1 = MakeMachine(false);
                TransitOutcome o1 = m1.BeginTransit(new TransitRequest { RequestId = "r1", FromPortalId = 1, Cost = 30, PermissionExpiresAtTick = 10 }, 5);
                Check(o1.State == TransitState.LoadingTarget && m1.Balance == 100 && m1.PlayerPos.X == 1, "loading should not charge or move");
                TransitOutcome o2 = m1.Cancel();
                Check(o2.State == TransitState.Cancelled && o2.Reason == TransitReason.CancelledByPlayer && m1.Balance == 100 && m1.PlayerPos.X == 1, "cancel keeps origin and balance");

                PortalTransitMachine m2 = MakeMachine(false);
                m2.BeginTransit(new TransitRequest { RequestId = "r2", FromPortalId = 1, Cost = 30, PermissionExpiresAtTick = 10 }, 5);
                m2.SetPortalIntact(2, false);
                TransitOutcome o3 = m2.Step(6);
                Check(o3.State == TransitState.Failed && o3.Reason == TransitReason.PortalDestroyed && m2.Balance == 100 && m2.PlayerPos.X == 1, "destroyed portal stays at origin");

                PortalTransitMachine m3 = MakeMachine(false);
                m3.BeginTransit(new TransitRequest { RequestId = "r3", FromPortalId = 1, Cost = 30, PermissionExpiresAtTick = 10 }, 5);
                m3.SetChunkLoaded(1, false);
                TransitOutcome o4 = m3.Step(6);
                Check(o4.State == TransitState.Failed && o4.Reason == TransitReason.Unloaded && m3.Balance == 100, "unloaded source fails without charge");

                PortalTransitMachine m4 = MakeMachine(false);
                m4.BeginTransit(new TransitRequest { RequestId = "r4", FromPortalId = 1, Cost = 30, PermissionExpiresAtTick = 10 }, 5);
                TransitOutcome o5 = m4.Step(11);
                Check(o5.State == TransitState.Failed && o5.Reason == TransitReason.PermissionExpired && m4.Balance == 100, "expired permission fails without charge");

                PortalTransitMachine m5 = MakeMachine(true);
                TransitRequest req5 = new TransitRequest { RequestId = "r5", FromPortalId = 1, Cost = 25, PermissionExpiresAtTick = 10 };
                TransitOutcome o6 = m5.BeginTransit(req5, 5);
                TransitOutcome o7 = m5.BeginTransit(req5, 6);
                Check(o6.State == TransitState.Arrived && o6.Charged == 25 && m5.Balance == 75 && m5.PlayerPos.X == 64 && m5.PlayerPos.Y == 21, "arrived safely");
                Check(o7.Replayed && o7.Charged == 0 && m5.Balance == 75, "replay must not double charge");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
