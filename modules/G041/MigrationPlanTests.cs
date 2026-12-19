using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G041
{
    public static class MigrationPlanTests
    {
        public static int Main()
        {
            int failures = 0;
            MigrationStep s12 = new MigrationStep(1, 2, delegate(IDictionary<string, string> d) { d["save.v2"] = "1"; return true; });
            MigrationStep s23 = new MigrationStep(2, 3, delegate(IDictionary<string, string> d) { d["save.v3"] = d["item.ore"]; return true; });
            MigrationStep s34 = new MigrationStep(3, 4, delegate(IDictionary<string, string> d) { d["save.v4"] = "1"; return true; });
            MigrationStep s23Fail = new MigrationStep(2, 3, delegate(IDictionary<string, string> d) { d["dirty"] = "1"; return false; });
            MigrationStep s23Throw = new MigrationStep(2, 3, delegate(IDictionary<string, string> d) { d["dirty"] = "1"; throw new InvalidOperationException(); });
            Dictionary<string, string> src = new Dictionary<string, string> { { "item.ore", "10" } };
            MigrationResult r1 = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23 }, 8);
            failures += Check(r1.Status == MigrationStatus.Migrated && r1.ResultVersion == 3 && !r1.ReadOnly && r1.Payload["save.v3"] == "10" && !src.ContainsKey("save.v2"), "normal");
            MigrationResult rRepeat = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23 }, 8);
            failures += Check(rRepeat.Status == MigrationStatus.Migrated && rRepeat.Payload["save.v3"] == "10" && src.Count == 1, "repeat");
            MigrationResult rSame = MigrationPlanner.Migrate(3, 3, r1.Payload, new[] { s12, s23 }, 8);
            failures += Check(rSame.Status == MigrationStatus.UpToDate && rSame.ResultVersion == 3 && !rSame.ReadOnly, "uptodate");
            MigrationResult rFuture = MigrationPlanner.Migrate(5, 3, src, new[] { s12, s23 }, 8);
            failures += Check(rFuture.Status == MigrationStatus.FutureVersionReadOnlyRejected && rFuture.ReadOnly && rFuture.Payload == null && src.Count == 1, "future");
            MigrationResult rFutureMax = MigrationPlanner.Migrate(int.MaxValue, 3, src, new[] { s12, s23 }, 8);
            failures += Check(rFutureMax.Status == MigrationStatus.FutureVersionReadOnlyRejected && rFutureMax.ReadOnly && rFutureMax.Payload == null, "futureMax");
            MigrationResult rGap = MigrationPlanner.Migrate(1, 4, src, new[] { s12, s34 }, 8);
            failures += Check(rGap.Status == MigrationStatus.MissingIntermediateVersion && rGap.FailedAtVersion == 2 && rGap.ReadOnly && rGap.Payload == null && src.Count == 1, "gap");
            MigrationResult rFail = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23Fail }, 8);
            failures += Check(rFail.Status == MigrationStatus.StepFailed && rFail.FailedAtVersion == 2 && rFail.ReadOnly && rFail.Payload == null && src.Count == 1, "stepFail");
            MigrationResult rThrow = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23Throw }, 8);
            failures += Check(rThrow.Status == MigrationStatus.StepFailed && rThrow.FailedAtVersion == 2 && rThrow.Payload == null && src.Count == 1, "stepThrow");
            MigrationResult rRecover = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23 }, 8);
            failures += Check(rRecover.Status == MigrationStatus.Migrated && rRecover.ResultVersion == 3 && rRecover.Payload["save.v3"] == "10", "recover");
            MigrationResult rLimit = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s23 }, 1);
            failures += Check(rLimit.Status == MigrationStatus.StepLimitExceeded && rLimit.FailedAtVersion == 2 && rLimit.Payload == null, "limit");
            MigrationResult rBound = MigrationPlanner.Migrate(0, 3, src, new[] { s12 }, 8);
            MigrationResult rNull = MigrationPlanner.Migrate(1, 3, null, new[] { s12 }, 8);
            MigrationResult rMaxSame = MigrationPlanner.Migrate(int.MaxValue, int.MaxValue, src, null, 0);
            MigrationResult rOverflowStep = MigrationPlanner.Migrate(1, 3, src, new[] { new MigrationStep(int.MaxValue, int.MaxValue, delegate(IDictionary<string, string> d) { return true; }) }, 8);
            MigrationResult rDupStep = MigrationPlanner.Migrate(1, 3, src, new[] { s12, s12 }, 8);
            failures += Check(rBound.Status == MigrationStatus.InvalidInput && rNull.Status == MigrationStatus.InvalidInput && rMaxSame.Status == MigrationStatus.UpToDate && rOverflowStep.Status == MigrationStatus.InvalidInput && rDupStep.Status == MigrationStatus.InvalidInput, "bounds");
            Console.WriteLine(failures == 0 ? "PASS" : "FAIL: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static int Check(bool condition, string name)
        {
            if (condition) return 0;
            Console.Error.WriteLine("FAILED: " + name);
            return 1;
        }
    }
}
