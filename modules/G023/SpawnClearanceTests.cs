using System;

namespace StarGate.Proposals.G023
{
    public static class SpawnClearanceTests
    {
        private static int _failures;

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        public static int Main()
        {
            SpawnClearanceConfig cfg = new SpawnClearanceConfig(1, 2, 2, 1, 32);
            Func<int, int, int, bool> flat = delegate(int x, int y, int z) { return y <= 0; };

            SpawnCheckResult ok = SpawnClearance.Evaluate(0, 1, 0, cfg, flat);
            Check(ok.IsValid && ok.Reason == SpawnFailureReason.None, "normal flat spawn");

            SpawnCheckResult repeat = SpawnClearance.Evaluate(0, 1, 0, cfg, flat);
            Check(repeat.IsValid == ok.IsValid && repeat.Reason == ok.Reason, "repeated input");

            Func<int, int, int, bool> ceilingOk = delegate(int x, int y, int z) { return y <= 0 || y == 3; };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, ceilingOk).IsValid, "headroom exact boundary");

            Func<int, int, int, bool> ceilingLow = delegate(int x, int y, int z) { return y <= 0 || (x == 0 && y == 2 && z == 0); };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, ceilingLow).Reason == SpawnFailureReason.InsufficientHeadroom, "headroom blocked");

            Func<int, int, int, bool> diagBlock = delegate(int x, int y, int z) { return y <= 0 || (x == 1 && y == 1 && z == 1); };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, diagBlock).IsValid, "radius circular boundary");

            Func<int, int, int, bool> sideBlock = delegate(int x, int y, int z) { return y <= 0 || (x == 1 && y == 1 && z == 0); };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, sideBlock).Reason == SpawnFailureReason.BlockedRadius, "radius blocked");

            Func<int, int, int, bool> dropOk = delegate(int x, int y, int z) { return x == 2 ? y <= -2 : y <= 0; };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, dropOk).IsValid, "cliff drop boundary");

            Func<int, int, int, bool> cliff = delegate(int x, int y, int z) { return x == 2 ? y <= -3 : y <= 0; };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, cliff).Reason == SpawnFailureReason.CliffHazard, "cliff hazard");

            Func<int, int, int, bool> hole = delegate(int x, int y, int z) { return y <= 0 && !(x == 0 && y == 0 && z == 0); };
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, hole).Reason == SpawnFailureReason.NoGround, "no ground");

            Check(SpawnClearance.Evaluate(int.MaxValue, 1, 0, cfg, flat).Reason == SpawnFailureReason.CoordinateOverflow, "overflow x");
            Check(SpawnClearance.Evaluate(0, int.MinValue, 0, cfg, flat).Reason == SpawnFailureReason.CoordinateOverflow, "overflow y min");
            Check(SpawnClearance.Evaluate(0, int.MaxValue, 0, cfg, flat).Reason == SpawnFailureReason.CoordinateOverflow, "overflow y max");
            Check(SpawnClearance.Evaluate(0, 1, 0, null, flat).Reason == SpawnFailureReason.InvalidInput, "null config");
            Check(SpawnClearance.Evaluate(0, 1, 0, cfg, null).Reason == SpawnFailureReason.InvalidInput, "null delegate");
            Check(SpawnClearance.Evaluate(0, 1, 0, new SpawnClearanceConfig(1, 0, 2, 1, 32), flat).Reason == SpawnFailureReason.InvalidConfig, "invalid headroom");
            Check(SpawnClearance.Evaluate(0, 1, 0, new SpawnClearanceConfig(33, 2, 2, 0, 32), flat).Reason == SpawnFailureReason.InvalidConfig, "radius exceeds chunk");

            SpawnClearanceSession session = new SpawnClearanceSession();
            Check(!session.TryApply(0, 1, 0, cfg, cliff).IsValid && !session.HasValidSpawn, "no write on initial fail");
            Check(session.TryApply(4, 1, 4, cfg, flat).IsValid && session.HasValidSpawn && session.SpawnX == 4 && session.SpawnZ == 4, "recover on valid");
            Check(!session.TryApply(9, 1, 9, cfg, delegate(int x, int y, int z) { return false; }).IsValid, "fail after valid");
            Check(session.HasValidSpawn && session.SpawnX == 4 && session.SpawnY == 1 && session.SpawnZ == 4, "no partial write on later fail");
            Check(session.TryApply(4, 1, 4, cfg, flat).IsValid && session.SpawnX == 4, "repeated apply");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
