using System;
using System.Collections.Generic;

namespace StarGate.Proposals.SpawnFinder
{
    internal sealed class MockWorld : ISpawnWorld
    {
        private readonly Dictionary<string, CellKind> _cells = new Dictionary<string, CellKind>();
        private readonly HashSet<string> _beds = new HashSet<string>();
        private readonly CellKind _defaultCell;
        public MockWorld(CellKind defaultCell) { _defaultCell = defaultCell; }
        private static string Key(int x, int y, int z) { return x + "," + y + "," + z; }
        public void Set(int x, int y, int z, CellKind k) { _cells[Key(x, y, z)] = k; }
        public void SetSafe(int x, int y, int z) { Set(x, y - 1, z, CellKind.Solid); Set(x, y, z, CellKind.Empty); Set(x, y + 1, z, CellKind.Empty); }
        public void SetBed(int x, int y, int z) { _beds.Add(Key(x, y, z)); }
        public CellKind GetCell(int x, int y, int z) { CellKind k; return _cells.TryGetValue(Key(x, y, z), out k) ? k : _defaultCell; }
        public bool HasValidBed(int x, int y, int z) { return _beds.Contains(Key(x, y, z)); }
    }

    public static class SpawnFinderTests
    {
        private static int _failures = 0;
        private static void Assert(bool cond, string name) { if (!cond) { _failures++; Console.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            SpawnConfig cfg = new SpawnConfig();
            // 1. 優先床旁且跨負座標區塊邊界 (-32)
            MockWorld w1 = new MockWorld(CellKind.Solid);
            w1.SetBed(-33, -4, -32);
            w1.SetSafe(-32, -4, -32);
            SpawnResult r1 = SpawnFinder.Find(w1, new VoxelCoord(0, 0, 0), new VoxelCoord(-33, -4, -32), cfg);
            Assert(r1.Found && r1.UsedBed && r1.Position.Equals(new VoxelCoord(-32, -4, -32)), "BedPriorityNegCoords");

            // 2. 床被拆後改用回退原點搜尋並避開液體與危險
            MockWorld w2 = new MockWorld(CellKind.Empty);
            w2.Set(0, -1, 0, CellKind.Liquid);
            w2.Set(1, -1, 0, CellKind.Solid); w2.Set(1, 0, 0, CellKind.Hazard);
            w2.SetSafe(-1, 0, 0);
            SpawnResult r2 = SpawnFinder.Find(w2, new VoxelCoord(0, 0, 0), new VoxelCoord(10, 0, 10), cfg);
            Assert(r2.Found && !r2.UsedBed && r2.Position.Equals(new VoxelCoord(-1, 0, 0)), "BedRemovedFallbackAvoidHazard");

            // 3. 封死空間回傳 NoSafeSpot
            MockWorld w3 = new MockWorld(CellKind.Solid);
            SpawnResult r3 = SpawnFinder.Find(w3, new VoxelCoord(-1, 5, -1), null, new SpawnConfig { MaxRadius = 2, MaxVerticalOffset = 1 });
            Assert(!r3.Found && r3.Failure == SpawnFailure.NoSafeSpot, "SealedNoSafeSpot");

            // 4. 半徑限制與搜尋預算限制
            MockWorld w4 = new MockWorld(CellKind.Solid);
            w4.SetSafe(3, 0, 0);
            SpawnResult r4a = SpawnFinder.Find(w4, new VoxelCoord(0, 0, 0), null, new SpawnConfig { MaxRadius = 2, MaxVerticalOffset = 1 });
            Assert(!r4a.Found && r4a.Failure == SpawnFailure.NoSafeSpot, "RadiusLimit");
            SpawnResult r4b = SpawnFinder.Find(w4, new VoxelCoord(0, 0, 0), null, new SpawnConfig { MaxRadius = 4, MaxVerticalOffset = 1, MaxChecks = 5 });
            Assert(!r4b.Found && r4b.Failure == SpawnFailure.BudgetExceeded && r4b.CheckedCount == 5, "BudgetLimit");

            // 5. 無效參數與可重現性
            SpawnResult r5 = SpawnFinder.Find(w1, new VoxelCoord(0, 0, 0), null, new SpawnConfig { MaxChecks = 0 });
            Assert(!r5.Found && r5.Failure == SpawnFailure.InvalidConfig, "InvalidConfig");
            SpawnResult r1Repeat = SpawnFinder.Find(w1, new VoxelCoord(0, 0, 0), new VoxelCoord(-33, -4, -32), cfg);
            Assert(r1Repeat.Position.Equals(r1.Position) && r1Repeat.CheckedCount == r1.CheckedCount, "Deterministic");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
