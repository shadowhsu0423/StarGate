using System;

namespace StarGate.Proposals.G027
{
    public static class MeshRevisionTests
    {
        private static int failures;
        private static void Check(bool cond, string name)
        {
            if (cond) return;
            failures++;
            Console.Error.WriteLine("FAIL: " + name);
        }

        public static int Main()
        {
            MeshWritebackConfig def = MeshWritebackConfig.Default;
            MeshRevisionState s = default(MeshRevisionState);
            Check(MeshRevisionMachine.Unload(s).Status == MeshOpStatus.AlreadyUnloaded, "dup-unload");
            Check(MeshRevisionMachine.BeginBuild(s).Status == MeshOpStatus.NotLoaded, "build-unloaded");
            Check(MeshRevisionMachine.ApplyResult(s, def, default(MeshTicket), 1, true).Status == MeshOpStatus.InvalidTicket, "zero-ticket");

            MeshStepResult r = MeshRevisionMachine.Load(s, def);
            Check(r.Status == MeshOpStatus.Ok && r.State.Generation == 1UL && r.State.NeedsBuild, "load-1");
            s = r.State;
            Check(MeshRevisionMachine.Load(s, def).Status == MeshOpStatus.AlreadyLoaded, "dup-load");

            MeshStepResult b1 = MeshRevisionMachine.BeginBuild(s);
            Check(b1.Status == MeshOpStatus.Ok && b1.Ticket.DataVersion == 1UL, "begin-1");
            s = b1.State;
            Check(MeshRevisionMachine.BeginBuild(s).Status == MeshOpStatus.DuplicateJob, "dup-job");

            MeshStepResult badMesh = MeshRevisionMachine.ApplyResult(s, def, b1.Ticket, 0, true);
            Check(badMesh.Status == MeshOpStatus.InvalidMesh && badMesh.State.AppliedMeshId == 0 && badMesh.State.HasPendingJob, "invalid-mesh-atomic");
            MeshStepResult fail1 = MeshRevisionMachine.ApplyResult(s, def, b1.Ticket, 0, false);
            Check(fail1.Status == MeshOpStatus.BuildFailed && !fail1.State.HasPendingJob && fail1.State.AppliedMeshId == 0, "fail-recover");
            MeshStepResult b1Retry = MeshRevisionMachine.BeginBuild(fail1.State);
            MeshStepResult a1 = MeshRevisionMachine.ApplyResult(b1Retry.State, def, b1Retry.Ticket, 101, true);
            Check(b1Retry.Status == MeshOpStatus.Ok && a1.Status == MeshOpStatus.Ok && a1.State.AppliedMeshId == 101 && !a1.State.NeedsBuild, "apply-1");
            s = a1.State;
            Check(MeshRevisionMachine.BeginBuild(s).Status == MeshOpStatus.UpToDate, "up-to-date");
            Check(MeshRevisionMachine.ApplyResult(s, def, b1Retry.Ticket, 101, true).Status == MeshOpStatus.DuplicateWriteback, "dup-apply");

            s = MeshRevisionMachine.MarkDirty(s, def).State;
            MeshStepResult b2 = MeshRevisionMachine.BeginBuild(s);
            s = MeshRevisionMachine.MarkDirty(b2.State, def).State;
            Check(MeshRevisionMachine.ApplyResult(s, def, b2.Ticket, 102, true).Status == MeshOpStatus.StaleVersion, "late-strict");
            MeshWritebackConfig inter = new MeshWritebackConfig(ulong.MaxValue, ulong.MaxValue, true);
            MeshStepResult b3 = MeshRevisionMachine.BeginBuild(s);
            MeshStepResult a2 = MeshRevisionMachine.ApplyResult(b3.State, inter, b2.Ticket, 102, true);
            Check(a2.Status == MeshOpStatus.Ok && a2.State.AppliedMeshId == 102 && a2.State.HasPendingJob, "inter-apply");
            MeshStepResult a3 = MeshRevisionMachine.ApplyResult(a2.State, inter, b3.Ticket, 103, true);
            Check(a3.Status == MeshOpStatus.Ok && a3.State.AppliedMeshId == 103 && !a3.State.HasPendingJob, "latest-apply");
            Check(MeshRevisionMachine.ApplyResult(a3.State, inter, b2.Ticket, 102, true).Status == MeshOpStatus.StaleVersion, "late-after-apply");

            MeshStepResult u1 = MeshRevisionMachine.Unload(a3.State);
            Check(MeshRevisionMachine.ApplyResult(u1.State, def, b3.Ticket, 103, true).Status == MeshOpStatus.NotLoaded, "late-unloaded");
            MeshRevisionState s2 = MeshRevisionMachine.Load(u1.State, def).State;
            Check(MeshRevisionMachine.ApplyResult(s2, def, b3.Ticket, 103, true).Status == MeshOpStatus.StaleGeneration, "late-reloaded");
            Check(MeshRevisionMachine.ApplyResult(s2, def, new MeshTicket(2UL, 9UL), 104, true).Status == MeshOpStatus.InvalidTicket, "future-ver");

            MeshWritebackConfig lim = new MeshWritebackConfig(2UL, 2UL, false);
            Check(MeshRevisionMachine.Load(MeshRevisionMachine.Unload(s2).State, lim).Status == MeshOpStatus.GenerationOverflow, "gen-overflow");
            MeshRevisionState mv = MeshRevisionMachine.MarkDirty(s2, lim).State;
            Check(MeshRevisionMachine.MarkDirty(mv, lim).Status == MeshOpStatus.VersionOverflow && mv.DataVersion == 2UL, "ver-overflow");
            MeshRevisionState maxG = new MeshRevisionState(false, ulong.MaxValue, 0UL, 0UL, 0, false, 0UL);
            MeshRevisionState maxV = new MeshRevisionState(true, 1UL, ulong.MaxValue, 0UL, 0, false, 0UL);
            Check(MeshRevisionMachine.Load(maxG, def).Status == MeshOpStatus.GenerationOverflow, "ulong-gen-overflow");
            Check(MeshRevisionMachine.MarkDirty(maxV, def).Status == MeshOpStatus.VersionOverflow, "ulong-ver-overflow");
            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
