using System;

namespace StarGate.Proposals.CellRay
{
    public static class CellRayTests
    {
        private static int failures;

        private static void Assert(bool condition, string name)
        {
            if (!condition)
            {
                failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        public static int Main()
        {
            CellRayConfig cfg = CellRayConfig.Default();

            // 1. 負座標命中與前一可放置格
            CellRayHit neg = CellRayCaster.Cast(
                new RayVec3(-0.2, -0.2, -0.2), new RayVec3(-1.0, 0.0, 0.0),
                delegate(CellCoord c) { return c.X == -3 && c.Y == -1 && c.Z == -1; }, cfg);
            Assert(neg.Status == RayStatus.Hit && neg.HitCell.Equals(new CellCoord(-3, -1, -1)) &&
                   neg.HasPlaceCell && neg.PlaceCell.Equals(new CellCoord(-2, -1, -1)), "NegativeCoords");

            // 2. 軸平行（純 +Y）
            CellRayHit axis = CellRayCaster.Cast(
                new RayVec3(0.5, 0.2, 0.5), new RayVec3(0.0, 2.0, 0.0),
                delegate(CellCoord c) { return c.X == 0 && c.Y == 3 && c.Z == 0; }, cfg);
            Assert(axis.Status == RayStatus.Hit && axis.HitCell.Equals(new CellCoord(0, 3, 0)) &&
                   axis.PlaceCell.Equals(new CellCoord(0, 2, 0)), "AxisParallel");

            // 3. 格線起步（往負方向不重複滯留原格）
            CellRayHit grid = CellRayCaster.Cast(
                new RayVec3(1.0, 0.5, 0.5), new RayVec3(-1.0, 0.0, 0.0),
                delegate(CellCoord c) { return c.X == -1 && c.Y == 0 && c.Z == 0; }, cfg);
            Assert(grid.Status == RayStatus.Hit && grid.HitCell.Equals(new CellCoord(-1, 0, 0)) &&
                   grid.PlaceCell.Equals(new CellCoord(0, 0, 0)), "GridStartNegative");

            // 4. 零向量
            CellRayHit zero = CellRayCaster.Cast(
                new RayVec3(0.5, 0.5, 0.5), new RayVec3(0.0, 0.0, 0.0),
                delegate(CellCoord c) { return true; }, cfg);
            Assert(zero.Status == RayStatus.InvalidInput && !zero.HasPlaceCell, "ZeroVector");

            // 5. 從實心開始
            CellRayHit solid = CellRayCaster.Cast(
                new RayVec3(0.5, 0.5, 0.5), new RayVec3(1.0, 0.0, 0.0),
                delegate(CellCoord c) { return c.X == 0 && c.Y == 0 && c.Z == 0; }, cfg);
            Assert(solid.Status == RayStatus.StartedInSolid && !solid.HasPlaceCell &&
                   solid.HitCell.Equals(new CellCoord(0, 0, 0)), "StartedInSolid");

            // 6. 稜角相等規則（固定 X -> Y -> Z）
            CellRayHit tie = CellRayCaster.Cast(
                new RayVec3(0.0, 0.0, 0.0), new RayVec3(1.0, 1.0, 1.0),
                delegate(CellCoord c) { return c.X == 1 && c.Y == 0 && c.Z == 0; }, cfg);
            Assert(tie.Status == RayStatus.Hit && tie.HitCell.Equals(new CellCoord(1, 0, 0)) &&
                   tie.PlaceCell.Equals(new CellCoord(0, 0, 0)), "CornerTieBreakXYZ");

            // 7. 有限距離與非法輸入
            CellRayHit far = CellRayCaster.Cast(
                new RayVec3(0.5, 0.5, 0.5), new RayVec3(1.0, 0.0, 0.0),
                delegate(CellCoord c) { return c.X == 5; }, new CellRayConfig(3.0, 16, 1e-9));
            Assert(far.Status == RayStatus.Miss, "FiniteDistance");
            CellRayHit bad = CellRayCaster.Cast(
                new RayVec3(double.NaN, 0.0, 0.0), new RayVec3(1.0, 0.0, 0.0),
                delegate(CellCoord c) { return false; }, cfg);
            Assert(bad.Status == RayStatus.InvalidInput, "NaNOrigin");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
