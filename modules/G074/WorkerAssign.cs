using System;
using System.Collections.Generic;
namespace StarGate.Proposals.G074
{
    public enum AssignStatus
    {
        Ok, InvalidInput, WorkerNotFound, JobNotFound,
        WorkerBusy, Unreachable, JobOccupied, AlreadyAssigned
    }
    public struct GridPos
    {
        public readonly int X, Y, Z;
        public GridPos(int x, int y, int z) { X = x; Y = y; Z = z; }
    }
    public sealed class AssignConfig
    {
        public readonly int MaxReachDistance, MaxVerticalDelta;
        public AssignConfig(int maxReachDistance, int maxVerticalDelta)
        {
            if (maxReachDistance < 0 || maxVerticalDelta < 0) throw new ArgumentOutOfRangeException("maxReachDistance");
            MaxReachDistance = maxReachDistance; MaxVerticalDelta = maxVerticalDelta;
        }
    }
    public sealed class WorkerInfo
    {
        public readonly string Id, JobId;
        public readonly GridPos Pos;
        public readonly bool BusyLocked;
        public WorkerInfo(string id, GridPos pos, bool busyLocked, string jobId) { Id = id; Pos = pos; BusyLocked = busyLocked; JobId = jobId; }
    }
    public sealed class JobInfo
    {
        public readonly string Id, WorkerId;
        public readonly GridPos Pos;
        public readonly bool Reachable;
        public JobInfo(string id, GridPos pos, bool reachable, string workerId) { Id = id; Pos = pos; Reachable = reachable; WorkerId = workerId; }
    }
    public sealed class AssignResult
    {
        public readonly AssignStatus Status;
        public readonly AssignState State;
        public AssignResult(AssignStatus status, AssignState state) { Status = status; State = state; }
    }
    public sealed class AssignState
    {
        private readonly Dictionary<string, WorkerInfo> workers;
        private readonly Dictionary<string, JobInfo> jobs;
        public readonly int Version;
        public AssignState(IEnumerable<WorkerInfo> workerList, IEnumerable<JobInfo> jobList, int version)
        {
            workers = new Dictionary<string, WorkerInfo>(StringComparer.Ordinal);
            jobs = new Dictionary<string, JobInfo>(StringComparer.Ordinal);
            if (workerList != null) foreach (WorkerInfo w in workerList) if (w != null && !string.IsNullOrEmpty(w.Id)) workers[w.Id] = w;
            if (jobList != null) foreach (JobInfo j in jobList) if (j != null && !string.IsNullOrEmpty(j.Id)) jobs[j.Id] = j;
            Version = version < 0 ? 0 : version;
        }
        private AssignState(Dictionary<string, WorkerInfo> w, Dictionary<string, JobInfo> j, int version) { workers = w; jobs = j; Version = version; }
        public WorkerInfo GetWorker(string id) { WorkerInfo w; return (id != null && workers.TryGetValue(id, out w)) ? w : null; }
        public JobInfo GetJob(string id) { JobInfo j; return (id != null && jobs.TryGetValue(id, out j)) ? j : null; }
        public static bool IsReachable(GridPos from, GridPos to, bool jobReachable, AssignConfig cfg)
        {
            if (!jobReachable || cfg == null) return false;
            long dx = Math.Abs((long)from.X - (long)to.X), dy = Math.Abs((long)from.Y - (long)to.Y), dz = Math.Abs((long)from.Z - (long)to.Z);
            return dy <= cfg.MaxVerticalDelta && dx + dy + dz <= cfg.MaxReachDistance;
        }
        public AssignResult Assign(string workerId, string jobId, bool allowReassign, AssignConfig cfg)
        {
            if (string.IsNullOrEmpty(workerId) || string.IsNullOrEmpty(jobId) || cfg == null) return new AssignResult(AssignStatus.InvalidInput, this);
            WorkerInfo w = GetWorker(workerId);
            if (w == null) return new AssignResult(AssignStatus.WorkerNotFound, this);
            JobInfo j = GetJob(jobId);
            if (j == null) return new AssignResult(AssignStatus.JobNotFound, this);
            if (w.JobId == jobId && j.WorkerId == workerId) return new AssignResult(AssignStatus.AlreadyAssigned, this);
            if (w.BusyLocked || (w.JobId != null && !allowReassign)) return new AssignResult(AssignStatus.WorkerBusy, this);
            if (j.WorkerId != null && j.WorkerId != workerId) return new AssignResult(AssignStatus.JobOccupied, this);
            if (!IsReachable(w.Pos, j.Pos, j.Reachable, cfg)) return new AssignResult(AssignStatus.Unreachable, this);
            Dictionary<string, WorkerInfo> nw = new Dictionary<string, WorkerInfo>(workers, StringComparer.Ordinal);
            Dictionary<string, JobInfo> nj = new Dictionary<string, JobInfo>(jobs, StringComparer.Ordinal);
            JobInfo oldJob;
            if (w.JobId != null && nj.TryGetValue(w.JobId, out oldJob)) nj[oldJob.Id] = new JobInfo(oldJob.Id, oldJob.Pos, oldJob.Reachable, null);
            nw[w.Id] = new WorkerInfo(w.Id, w.Pos, w.BusyLocked, j.Id);
            nj[j.Id] = new JobInfo(j.Id, j.Pos, j.Reachable, w.Id);
            return new AssignResult(AssignStatus.Ok, new AssignState(nw, nj, Version == int.MaxValue ? 0 : Version + 1));
        }
        public AssignResult Unassign(string workerId)
        {
            if (string.IsNullOrEmpty(workerId)) return new AssignResult(AssignStatus.InvalidInput, this);
            WorkerInfo w = GetWorker(workerId);
            if (w == null) return new AssignResult(AssignStatus.WorkerNotFound, this);
            if (w.BusyLocked) return new AssignResult(AssignStatus.WorkerBusy, this);
            if (w.JobId == null) return new AssignResult(AssignStatus.Ok, this);
            Dictionary<string, WorkerInfo> nw = new Dictionary<string, WorkerInfo>(workers, StringComparer.Ordinal);
            Dictionary<string, JobInfo> nj = new Dictionary<string, JobInfo>(jobs, StringComparer.Ordinal);
            JobInfo oldJob;
            if (nj.TryGetValue(w.JobId, out oldJob)) nj[oldJob.Id] = new JobInfo(oldJob.Id, oldJob.Pos, oldJob.Reachable, null);
            nw[w.Id] = new WorkerInfo(w.Id, w.Pos, w.BusyLocked, null);
            return new AssignResult(AssignStatus.Ok, new AssignState(nw, nj, Version == int.MaxValue ? 0 : Version + 1));
        }
    }
}
