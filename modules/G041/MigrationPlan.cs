using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G041
{
    public enum MigrationStatus
    {
        UpToDate = 0,
        Migrated = 1,
        FutureVersionReadOnlyRejected = 2,
        MissingIntermediateVersion = 3,
        InvalidInput = 4,
        StepFailed = 5,
        StepLimitExceeded = 6
    }

    public sealed class MigrationStep
    {
        private readonly int _fromVersion;
        private readonly int _toVersion;
        private readonly Func<IDictionary<string, string>, bool> _apply;

        public MigrationStep(int fromVersion, int toVersion, Func<IDictionary<string, string>, bool> apply)
        {
            _fromVersion = fromVersion;
            _toVersion = toVersion;
            _apply = apply;
        }

        public int FromVersion { get { return _fromVersion; } }
        public int ToVersion { get { return _toVersion; } }
        public Func<IDictionary<string, string>, bool> Apply { get { return _apply; } }
    }

    public sealed class MigrationResult
    {
        private readonly MigrationStatus _status;
        private readonly int _sourceVersion;
        private readonly int _resultVersion;
        private readonly int _failedAtVersion;
        private readonly bool _readOnly;
        private readonly IDictionary<string, string> _payload;

        public MigrationResult(MigrationStatus status, int sourceVersion, int resultVersion, int failedAtVersion, bool readOnly, IDictionary<string, string> payload)
        {
            _status = status;
            _sourceVersion = sourceVersion;
            _resultVersion = resultVersion;
            _failedAtVersion = failedAtVersion;
            _readOnly = readOnly;
            _payload = payload;
        }

        public MigrationStatus Status { get { return _status; } }
        public int SourceVersion { get { return _sourceVersion; } }
        public int ResultVersion { get { return _resultVersion; } }
        public int FailedAtVersion { get { return _failedAtVersion; } }
        public bool ReadOnly { get { return _readOnly; } }
        public IDictionary<string, string> Payload { get { return _payload; } }
    }

    public static class MigrationPlanner
    {
        public static MigrationResult Migrate(int saveVersion, int targetVersion, IDictionary<string, string> sourcePayload, IEnumerable<MigrationStep> steps, int maxSteps)
        {
            if (saveVersion <= 0 || targetVersion <= 0 || sourcePayload == null || maxSteps < 0)
                return Fail(MigrationStatus.InvalidInput, saveVersion, saveVersion);
            if (saveVersion > targetVersion)
                return Fail(MigrationStatus.FutureVersionReadOnlyRejected, saveVersion, saveVersion);
            if (saveVersion == targetVersion)
                return new MigrationResult(MigrationStatus.UpToDate, saveVersion, targetVersion, 0, false, Clone(sourcePayload));

            Dictionary<int, MigrationStep> index = new Dictionary<int, MigrationStep>();
            if (steps != null)
            {
                foreach (MigrationStep step in steps)
                {
                    if (step == null || step.Apply == null || step.FromVersion <= 0 || step.FromVersion == int.MaxValue || step.ToVersion != step.FromVersion + 1 || index.ContainsKey(step.FromVersion))
                        return Fail(MigrationStatus.InvalidInput, saveVersion, step == null ? saveVersion : step.FromVersion);
                    index[step.FromVersion] = step;
                }
            }

            Dictionary<string, string> working = Clone(sourcePayload);
            int current = saveVersion;
            int executed = 0;
            while (current < targetVersion)
            {
                if (executed >= maxSteps)
                    return Fail(MigrationStatus.StepLimitExceeded, saveVersion, current);
                MigrationStep step;
                if (!index.TryGetValue(current, out step))
                    return Fail(MigrationStatus.MissingIntermediateVersion, saveVersion, current);
                Dictionary<string, string> scratch = Clone(working);
                bool ok;
                try { ok = step.Apply(scratch); }
                catch (Exception) { ok = false; }
                if (!ok)
                    return Fail(MigrationStatus.StepFailed, saveVersion, current);
                working = scratch;
                current = step.ToVersion;
                executed++;
            }
            return new MigrationResult(MigrationStatus.Migrated, saveVersion, current, 0, false, working);
        }

        private static MigrationResult Fail(MigrationStatus status, int sourceVersion, int failedAtVersion)
        {
            return new MigrationResult(status, sourceVersion, sourceVersion, failedAtVersion, true, null);
        }

        private static Dictionary<string, string> Clone(IDictionary<string, string> source)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(source.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in source)
                copy[kv.Key] = kv.Value;
            return copy;
        }
    }
}
