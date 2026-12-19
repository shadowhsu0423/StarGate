using System;

namespace StarGate.Proposals.G027
{
    public enum MeshOpStatus
    {
        Ok, AlreadyLoaded, AlreadyUnloaded, NotLoaded, UpToDate,
        DuplicateJob, DuplicateWriteback, StaleGeneration, StaleVersion,
        InvalidTicket, InvalidMesh, BuildFailed, GenerationOverflow, VersionOverflow
    }

    public struct MeshWritebackConfig
    {
        public readonly ulong MaxGeneration, MaxVersion;
        public readonly bool AllowIntermediate;
        public MeshWritebackConfig(ulong maxGeneration, ulong maxVersion, bool allowIntermediate)
        {
            MaxGeneration = maxGeneration < 1UL ? 1UL : maxGeneration;
            MaxVersion = maxVersion < 1UL ? 1UL : maxVersion;
            AllowIntermediate = allowIntermediate;
        }
        public static MeshWritebackConfig Default { get { return new MeshWritebackConfig(ulong.MaxValue, ulong.MaxValue, false); } }
    }

    public struct MeshTicket
    {
        public readonly ulong Generation, DataVersion;
        public MeshTicket(ulong generation, ulong dataVersion) { Generation = generation; DataVersion = dataVersion; }
    }

    public struct MeshRevisionState
    {
        public readonly bool IsLoaded, HasPendingJob;
        public readonly ulong Generation, DataVersion, AppliedVersion, PendingVersion;
        public readonly int AppliedMeshId;
        public MeshRevisionState(bool isLoaded, ulong generation, ulong dataVersion,
            ulong appliedVersion, int appliedMeshId, bool hasPendingJob, ulong pendingVersion)
        {
            IsLoaded = isLoaded; Generation = generation; DataVersion = dataVersion;
            AppliedVersion = appliedVersion; AppliedMeshId = appliedMeshId;
            HasPendingJob = hasPendingJob; PendingVersion = pendingVersion;
        }
        public bool NeedsBuild { get { return IsLoaded && DataVersion > AppliedVersion; } }
    }

    public struct MeshStepResult
    {
        public readonly MeshOpStatus Status;
        public readonly MeshRevisionState State;
        public readonly MeshTicket Ticket;
        public MeshStepResult(MeshOpStatus status, MeshRevisionState state, MeshTicket ticket) { Status = status; State = state; Ticket = ticket; }
    }

    public static class MeshRevisionMachine
    {
        public static MeshStepResult Load(MeshRevisionState s, MeshWritebackConfig cfg)
        {
            if (s.IsLoaded) return Fail(MeshOpStatus.AlreadyLoaded, s);
            ulong maxGen = cfg.MaxGeneration < 1UL ? 1UL : cfg.MaxGeneration;
            if (s.Generation >= maxGen) return Fail(MeshOpStatus.GenerationOverflow, s);
            return Ok(new MeshRevisionState(true, s.Generation + 1UL, 1UL, 0UL, 0, false, 0UL), default(MeshTicket));
        }
        public static MeshStepResult Unload(MeshRevisionState s)
        {
            if (!s.IsLoaded) return Fail(MeshOpStatus.AlreadyUnloaded, s);
            return Ok(new MeshRevisionState(false, s.Generation, 0UL, 0UL, 0, false, 0UL), default(MeshTicket));
        }
        public static MeshStepResult MarkDirty(MeshRevisionState s, MeshWritebackConfig cfg)
        {
            if (!s.IsLoaded) return Fail(MeshOpStatus.NotLoaded, s);
            ulong maxVer = cfg.MaxVersion < 1UL ? 1UL : cfg.MaxVersion;
            if (s.DataVersion >= maxVer) return Fail(MeshOpStatus.VersionOverflow, s);
            return Ok(new MeshRevisionState(true, s.Generation, s.DataVersion + 1UL, s.AppliedVersion, s.AppliedMeshId, s.HasPendingJob, s.PendingVersion), default(MeshTicket));
        }
        public static MeshStepResult BeginBuild(MeshRevisionState s)
        {
            if (!s.IsLoaded) return Fail(MeshOpStatus.NotLoaded, s);
            if (s.DataVersion <= s.AppliedVersion) return Fail(MeshOpStatus.UpToDate, s);
            if (s.HasPendingJob && s.PendingVersion == s.DataVersion) return Fail(MeshOpStatus.DuplicateJob, s);
            return Ok(new MeshRevisionState(true, s.Generation, s.DataVersion, s.AppliedVersion, s.AppliedMeshId, true, s.DataVersion), new MeshTicket(s.Generation, s.DataVersion));
        }
        public static MeshStepResult ApplyResult(MeshRevisionState s, MeshWritebackConfig cfg, MeshTicket ticket, int meshId, bool succeeded)
        {
            if (ticket.Generation == 0UL || ticket.DataVersion == 0UL) return Fail(MeshOpStatus.InvalidTicket, s);
            if (!s.IsLoaded) return Fail(MeshOpStatus.NotLoaded, s);
            if (ticket.Generation != s.Generation) return Fail(MeshOpStatus.StaleGeneration, s);
            if (ticket.DataVersion > s.DataVersion) return Fail(MeshOpStatus.InvalidTicket, s);
            if (ticket.DataVersion == s.AppliedVersion) return Fail(MeshOpStatus.DuplicateWriteback, s);
            if (ticket.DataVersion < s.AppliedVersion) return Fail(MeshOpStatus.StaleVersion, s);
            if (!cfg.AllowIntermediate && ticket.DataVersion < s.DataVersion) return Fail(MeshOpStatus.StaleVersion, s);
            if (!succeeded)
            {
                bool clear = s.HasPendingJob && s.PendingVersion == ticket.DataVersion;
                return Fail(MeshOpStatus.BuildFailed, clear ? new MeshRevisionState(true, s.Generation, s.DataVersion, s.AppliedVersion, s.AppliedMeshId, false, 0UL) : s);
            }
            if (meshId <= 0) return Fail(MeshOpStatus.InvalidMesh, s);
            bool keep = s.HasPendingJob && s.PendingVersion > ticket.DataVersion;
            return Ok(new MeshRevisionState(true, s.Generation, s.DataVersion, ticket.DataVersion, meshId, keep, keep ? s.PendingVersion : 0UL), default(MeshTicket));
        }
        private static MeshStepResult Fail(MeshOpStatus st, MeshRevisionState s) { return new MeshStepResult(st, s, default(MeshTicket)); }
        private static MeshStepResult Ok(MeshRevisionState s, MeshTicket t) { return new MeshStepResult(MeshOpStatus.Ok, s, t); }
    }
}
