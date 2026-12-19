using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G038
{
    public enum RotationError
    {
        None = 0, InvalidConfig = 1, EmptyBlueprint = 2,
        TooManyCells = 3, DuplicateCell = 4, OutOfBounds = 5, Overflow = 6
    }

    public struct GridInt3 : IEquatable<GridInt3>
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;
        public GridInt3(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool Equals(GridInt3 o) { return X == o.X && Y == o.Y && Z == o.Z; }
        public override bool Equals(object o) { return o is GridInt3 && Equals((GridInt3)o); }
        public override int GetHashCode() { unchecked { return ((X * 397) ^ Y) * 397 ^ Z; } }
    }

    public struct BlueprintCell : IEquatable<BlueprintCell>
    {
        public readonly GridInt3 Pos;
        public readonly int Facing;
        public BlueprintCell(GridInt3 pos, int facing) { Pos = pos; Facing = NormalizeTurns(facing); }
        public static int NormalizeTurns(int turns) { return ((turns % 4) + 4) % 4; }
        public bool Equals(BlueprintCell o) { return Pos.Equals(o.Pos) && Facing == o.Facing; }
    }

    public struct RotationConfig
    {
        public readonly int ChunkSize;
        public readonly int MaxAbsCoord;
        public readonly int MaxCells;
        public RotationConfig(int chunkSize, int maxAbsCoord, int maxCells) { ChunkSize = chunkSize; MaxAbsCoord = maxAbsCoord; MaxCells = maxCells; }
        public static RotationConfig Default() { return new RotationConfig(32, 32768, 4096); }
    }

    public sealed class BlueprintRotator
    {
        private GridInt3 _anchor;
        private BlueprintCell[] _cells;
        private int _orientation;
        private readonly RotationConfig _config;
        private BlueprintRotator(GridInt3 anchor, BlueprintCell[] cells, RotationConfig config) { _anchor = anchor; _cells = cells; _config = config; _orientation = 0; }
        public GridInt3 Anchor { get { return _anchor; } }
        public int Orientation { get { return _orientation; } }
        public RotationConfig Config { get { return _config; } }
        public BlueprintCell[] GetCellsSnapshot() { return (BlueprintCell[])_cells.Clone(); }

        public static bool TryCreate(GridInt3 anchor, BlueprintCell[] cells, RotationConfig config, out BlueprintRotator rotator, out RotationError error)
        {
            rotator = null;
            BlueprintCell[] validated;
            if (!TryRotateCells(anchor, cells, 0, config, out validated, out error)) return false;
            rotator = new BlueprintRotator(anchor, validated, config);
            return true;
        }

        public static bool TryRotateCells(GridInt3 anchor, BlueprintCell[] cells, int quarterTurnsCw, RotationConfig config, out BlueprintCell[] rotated, out RotationError error)
        {
            rotated = null;
            if (config.ChunkSize <= 0 || config.MaxAbsCoord <= 0 || config.MaxCells <= 0) { error = RotationError.InvalidConfig; return false; }
            if (cells == null || cells.Length == 0) { error = RotationError.EmptyBlueprint; return false; }
            if (cells.Length > config.MaxCells) { error = RotationError.TooManyCells; return false; }
            if (!InBounds(anchor, config.MaxAbsCoord)) { error = RotationError.OutOfBounds; return false; }
            int steps = BlueprintCell.NormalizeTurns(quarterTurnsCw);
            HashSet<GridInt3> seen = new HashSet<GridInt3>();
            BlueprintCell[] buffer = new BlueprintCell[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                BlueprintCell c = cells[i];
                if (!InBounds(c.Pos, config.MaxAbsCoord)) { error = RotationError.OutOfBounds; return false; }
                if (!seen.Add(c.Pos)) { error = RotationError.DuplicateCell; return false; }
                GridInt3 nextPos;
                try
                {
                    checked
                    {
                        int dx = c.Pos.X - anchor.X;
                        int dz = c.Pos.Z - anchor.Z;
                        int rx = steps == 0 ? dx : (steps == 1 ? dz : (steps == 2 ? -dx : -dz));
                        int rz = steps == 0 ? dz : (steps == 1 ? -dx : (steps == 2 ? -dz : dx));
                        nextPos = new GridInt3(anchor.X + rx, c.Pos.Y, anchor.Z + rz);
                    }
                }
                catch (OverflowException) { error = RotationError.Overflow; return false; }
                if (!InBounds(nextPos, config.MaxAbsCoord)) { error = RotationError.OutOfBounds; return false; }
                buffer[i] = new BlueprintCell(nextPos, c.Facing + steps);
            }
            rotated = buffer; error = RotationError.None; return true;
        }

        public bool TryRotate(int quarterTurnsCw, out RotationError error)
        {
            BlueprintCell[] nextCells;
            if (!TryRotateCells(_anchor, _cells, quarterTurnsCw, _config, out nextCells, out error)) return false;
            _cells = nextCells;
            _orientation = BlueprintCell.NormalizeTurns(_orientation + BlueprintCell.NormalizeTurns(quarterTurnsCw));
            return true;
        }

        public bool TrySetAnchor(GridInt3 newAnchor, out RotationError error)
        {
            if (!InBounds(newAnchor, _config.MaxAbsCoord)) { error = RotationError.OutOfBounds; return false; }
            _anchor = newAnchor; error = RotationError.None; return true;
        }

        private static bool InBounds(GridInt3 p, int limit)
        {
            return p.X >= -limit && p.X <= limit && p.Y >= -limit && p.Y <= limit && p.Z >= -limit && p.Z <= limit;
        }
    }
}
