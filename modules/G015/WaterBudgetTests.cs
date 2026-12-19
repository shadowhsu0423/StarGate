using System;

namespace StarGate.Proposals.WaterBudget
{
    public static class WaterBudgetTests
    {
        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception("FAIL: " + msg);
        }

        private static void AssertThrows<T>(Action act, string msg) where T : Exception
        {
            try { act(); } catch (T) { return; }
            throw new Exception("FAIL (no throw): " + msg);
        }

        public static int Main()
        {
            try
            {
                WaterBudgetGrid def = new WaterBudgetGrid(WaterBudgetConfig.CreateDefault());
                def.SetWater(0, 31, 0, 500);
                def.Step(1);
                Assert(def.TotalWater() == 500 && def.GetWater(0, 30, 0) == 500, "default 32^3 gravity");

                WaterBudgetConfig cfg = new WaterBudgetConfig(3, 3, 1, 100, 100, 100, 32);
                WaterBudgetGrid drain = new WaterBudgetGrid(cfg);
                drain.SetSolid(0, 1, 0, true);
                drain.SetSolid(2, 1, 0, true);
                drain.SetWater(0, 2, 0, 80);
                drain.SetWater(2, 2, 0, 80);
                drain.Step(12);
                Assert(drain.TotalWater() == 160, "drain conservation");
                Assert(drain.GetWater(0, 1, 0) == 0 && drain.GetWater(2, 1, 0) == 0, "obstacles block water");
                Assert(drain.GetWater(0, 0, 0) + drain.GetWater(1, 0, 0) + drain.GetWater(2, 0, 0) > 100, "single hole drain");

                WaterBudgetGrid cap = new WaterBudgetGrid(new WaterBudgetConfig(1, 3, 1, 10, 10, 10, 8));
                cap.SetWater(0, 0, 0, 10); cap.SetWater(0, 1, 0, 10); cap.SetWater(0, 2, 0, 10);
                cap.Step(4);
                Assert(cap.GetWater(0, 0, 0) == 10 && cap.GetWater(0, 1, 0) == 10 && cap.GetWater(0, 2, 0) == 10, "cell cap");

                WaterBudgetConfig dCfg = new WaterBudgetConfig(4, 4, 4, 50, 50, 50, 16);
                WaterBudgetGrid a = new WaterBudgetGrid(dCfg), b = new WaterBudgetGrid(dCfg);
                a.SetSolid(1, 0, 1, true); b.SetSolid(1, 0, 1, true);
                a.SetWater(0, 3, 0, 50); b.SetWater(0, 3, 0, 50);
                a.SetWater(3, 2, 3, 40); b.SetWater(3, 2, 3, 40);
                a.Step(8); b.Step(8);
                Assert(a.TotalWater() == 90 && b.TotalWater() == 90, "boundary closed");
                for (int y = 0; y < 4; y++)
                    for (int z = 0; z < 4; z++)
                        for (int x = 0; x < 4; x++)
                            Assert(a.GetWater(x, y, z) == b.GetWater(x, y, z), "determinism");

                AssertThrows<ArgumentOutOfRangeException>(delegate { new WaterBudgetConfig(0, 1, 1, 10, 10, 10, 1); }, "bad size");
                AssertThrows<ArgumentOutOfRangeException>(delegate { a.SetWater(-1, 0, 0, 1); }, "oob set");
                AssertThrows<ArgumentOutOfRangeException>(delegate { a.SetWater(0, 0, 0, 51); }, "over cap set");
                AssertThrows<InvalidOperationException>(delegate { a.SetWater(1, 0, 1, 1); }, "water in solid");
                AssertThrows<ArgumentOutOfRangeException>(delegate { a.Step(0); }, "step 0");
                AssertThrows<ArgumentOutOfRangeException>(delegate { a.Step(17); }, "step over max");
                Assert(a.TotalWater() == 90, "no partial commit on failure");

                Console.WriteLine("ALL WATERBUDGET TESTS PASSED");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
    }
}
