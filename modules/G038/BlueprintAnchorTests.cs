using System;

namespace StarGate.Proposals.G038
{
    public static class BlueprintAnchorTests
    {
        private static void Check(bool cond, string msg) { if (!cond) throw new Exception(msg); }

        private static bool SameCells(BlueprintCell[] a, BlueprintCell[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) return false;
            return true;
        }

        public static int Main()
        {
            RotationError err;
            BlueprintRotator r;
            RotationConfig cfg = RotationConfig.Default();
            GridInt3 anchor = new GridInt3(3, 1, -2);
            BlueprintCell[] lShape = new BlueprintCell[] {
                new BlueprintCell(new GridInt3(3, 1, -2), 0), new BlueprintCell(new GridInt3(4, 1, -2), 1),
                new BlueprintCell(new GridInt3(5, 2, -2), 2), new BlueprintCell(new GridInt3(5, 2, -1), 3)
            };
            Check(BlueprintRotator.TryCreate(anchor, lShape, cfg, out r, out err) && err == RotationError.None, "create");
            BlueprintCell[] orig = r.GetCellsSnapshot();
            orig[0] = new BlueprintCell(new GridInt3(99, 99, 99), 0);
            Check(SameCells(lShape, r.GetCellsSnapshot()), "snapshot isolation");
            Check(r.TryRotate(1, out err) && r.Orientation == 1, "rot1");
            Check(r.GetCellsSnapshot()[3].Pos.Equals(new GridInt3(4, 2, -4)) && r.GetCellsSnapshot()[3].Facing == 0, "asym step1");
            Check(r.TryRotate(1, out err) && r.TryRotate(1, out err) && r.TryRotate(1, out err), "rot2..4");
            Check(r.Orientation == 0 && SameCells(lShape, r.GetCellsSnapshot()), "4x cw restore");
            for (int i = 0; i < 4; i++) Check(r.TryRotate(-1, out err), "ccw");
            Check(r.Orientation == 0 && SameCells(lShape, r.GetCellsSnapshot()), "4x ccw restore");
            Check(r.TryRotate(0, out err) && r.TryRotate(4, out err) && r.TryRotate(-4, out err) && r.TryRotate(int.MinValue, out err), "idempotent");
            Check(r.Orientation == 0 && SameCells(lShape, r.GetCellsSnapshot()), "repeat unchanged");
            Check(r.TryRotate(int.MaxValue, out err) && r.Orientation == 3 && r.TryRotate(1, out err) && r.Orientation == 0, "intMax turn");
            BlueprintRotator bad;
            Check(!BlueprintRotator.TryCreate(anchor, lShape, new RotationConfig(0, 10, 10), out bad, out err) && err == RotationError.InvalidConfig, "bad cfg");
            Check(!BlueprintRotator.TryCreate(anchor, new BlueprintCell[0], cfg, out bad, out err) && err == RotationError.EmptyBlueprint, "empty");
            Check(!BlueprintRotator.TryCreate(anchor, lShape, new RotationConfig(32, 100, 2), out bad, out err) && err == RotationError.TooManyCells, "too many");
            BlueprintCell[] dup = new BlueprintCell[] { lShape[0], new BlueprintCell(lShape[0].Pos, 2) };
            Check(!BlueprintRotator.TryCreate(anchor, dup, cfg, out bad, out err) && err == RotationError.DuplicateCell, "dup");
            BlueprintCell[] ovf = new BlueprintCell[] { new BlueprintCell(new GridInt3(2000000000, 0, 0), 0) };
            BlueprintCell[] outCells;
            Check(!BlueprintRotator.TryRotateCells(new GridInt3(-2000000000, 0, 0), ovf, 1, new RotationConfig(32, int.MaxValue, 4), out outCells, out err) && err == RotationError.Overflow && outCells == null, "overflow");
            BlueprintCell[] edge = new BlueprintCell[] { new BlueprintCell(new GridInt3(8, 0, 0), 0), new BlueprintCell(new GridInt3(8, 0, 4), 1) };
            Check(BlueprintRotator.TryCreate(new GridInt3(8, 0, 0), edge, new RotationConfig(32, 10, 8), out r, out err), "edge create");
            Check(!r.TryRotate(1, out err) && err == RotationError.OutOfBounds, "oob fail");
            Check(r.Orientation == 0 && SameCells(edge, r.GetCellsSnapshot()), "no partial write");
            Check(!r.TrySetAnchor(new GridInt3(11, 0, 0), out err) && err == RotationError.OutOfBounds && r.Anchor.Equals(new GridInt3(8, 0, 0)), "anchor fail");
            Check(r.TryRotate(-1, out err) && r.Orientation == 3 && r.GetCellsSnapshot()[1].Pos.Equals(new GridInt3(4, 0, 0)), "recover");
            Console.WriteLine("G038 BlueprintAnchorTests: PASS");
            return 0;
        }
    }
}
