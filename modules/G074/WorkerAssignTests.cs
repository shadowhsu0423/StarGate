using System;
namespace StarGate.Proposals.G074
{
    public static class WorkerAssignTests
    {
        private static int failed;
        private static void Check(bool cond, string name)
        {
            if (!cond) { failed++; Console.WriteLine("FAIL: " + name); }
        }
        public static int Main()
        {
            AssignConfig cfg = new AssignConfig(32, 4);
            bool threw = false;
            try { new AssignConfig(-1, 0); } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "negative_config_throws");
            WorkerInfo[] ws = new WorkerInfo[]
            {
                new WorkerInfo("worker.a", new GridPos(0, 0, 0), false, null),
                new WorkerInfo("worker.b", new GridPos(0, 0, 0), true, null),
                new WorkerInfo("worker.c", new GridPos(int.MinValue, 0, 0), false, null)
            };
            JobInfo[] js = new JobInfo[]
            {
                new JobInfo("job.near", new GridPos(16, 4, 12), true, null),
                new JobInfo("job.alt", new GridPos(2, 0, 1), true, null),
                new JobInfo("job.far", new GridPos(40, 0, 0), true, null),
                new JobInfo("job.high", new GridPos(0, 5, 0), true, null),
                new JobInfo("job.blocked", new GridPos(1, 0, 0), false, null),
                new JobInfo("job.max", new GridPos(int.MaxValue, 0, 0), true, null)
            };
            AssignState s0 = new AssignState(ws, js, int.MaxValue);
            AssignResult r1 = s0.Assign("worker.a", "job.near", false, cfg);
            Check(r1.Status == AssignStatus.Ok && r1.State.Version == 0, "exact_boundary_and_version_wrap");
            Check(r1.State.GetWorker("worker.a").JobId == "job.near" && r1.State.GetJob("job.near").WorkerId == "worker.a", "bidirectional_link");
            Check(s0.GetWorker("worker.a").JobId == null, "original_state_immutable");
            AssignResult rDup = r1.State.Assign("worker.a", "job.near", false, cfg);
            Check(rDup.Status == AssignStatus.AlreadyAssigned && ReferenceEquals(rDup.State, r1.State), "duplicate_assign");
            AssignResult rBusy1 = r1.State.Assign("worker.b", "job.alt", true, cfg);
            Check(rBusy1.Status == AssignStatus.WorkerBusy && ReferenceEquals(rBusy1.State, r1.State), "busy_locked_assign");
            Check(r1.State.Unassign("worker.b").Status == AssignStatus.WorkerBusy, "busy_locked_unassign");
            AssignResult rBusy2 = r1.State.Assign("worker.a", "job.alt", false, cfg);
            Check(rBusy2.Status == AssignStatus.WorkerBusy && rBusy2.State.GetWorker("worker.a").JobId == "job.near", "busy_without_reassign");
            AssignResult rFailRe = r1.State.Assign("worker.a", "job.far", true, cfg);
            Check(rFailRe.Status == AssignStatus.Unreachable && ReferenceEquals(rFailRe.State, r1.State), "unreachable_distance_no_partial");
            Check(r1.State.Assign("worker.a", "job.high", true, cfg).Status == AssignStatus.Unreachable, "unreachable_vertical");
            Check(r1.State.Assign("worker.a", "job.blocked", true, cfg).Status == AssignStatus.Unreachable, "unreachable_flag");
            Check(r1.State.Assign("worker.c", "job.max", false, cfg).Status == AssignStatus.Unreachable, "extreme_coord_no_overflow");
            Check(r1.State.GetJob("job.near").WorkerId == "worker.a", "old_job_intact_after_fail");
            AssignResult rRe = r1.State.Assign("worker.a", "job.alt", true, cfg);
            Check(rRe.Status == AssignStatus.Ok && rRe.State.GetJob("job.near").WorkerId == null && rRe.State.GetJob("job.alt").WorkerId == "worker.a", "reassign_recovery");
            Check(rRe.State.Assign("worker.c", "job.alt", false, cfg).Status == AssignStatus.JobOccupied, "job_occupied");
            Check(rRe.State.Assign("", "job.alt", false, cfg).Status == AssignStatus.InvalidInput, "invalid_input");
            Check(rRe.State.Assign("worker.x", "job.alt", false, cfg).Status == AssignStatus.WorkerNotFound, "worker_not_found");
            Check(rRe.State.Assign("worker.a", "job.x", false, cfg).Status == AssignStatus.JobNotFound, "job_not_found");
            AssignResult rUn = rRe.State.Unassign("worker.a");
            Check(rUn.Status == AssignStatus.Ok && rUn.State.GetWorker("worker.a").JobId == null && rUn.State.GetJob("job.alt").WorkerId == null, "unassign_ok");
            AssignResult rUnDup = rUn.State.Unassign("worker.a");
            Check(rUnDup.Status == AssignStatus.Ok && ReferenceEquals(rUnDup.State, rUn.State), "unassign_duplicate");
            Console.WriteLine(failed == 0 ? "PASS" : "FAILED=" + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
