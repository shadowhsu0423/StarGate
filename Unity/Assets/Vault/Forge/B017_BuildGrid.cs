using System;
using System.Collections.Generic;

namespace StarGate.Business.Forge
{
    public struct Cell
    {
        public readonly int X,Y,Z;
        public Cell(int x,int y,int z) { X=x; Y=y; Z=z; }
        public bool Touches(Cell b)
        {
            return Math.Abs((long)X-b.X) + Math.Abs((long)Y-b.Y) + Math.Abs((long)Z-b.Z) == 1;
        }
    }

    public sealed class BuildGrid
    {
        readonly HashSet<Cell> solid;
        public BuildGrid(params Cell[] anchors)
        {
            solid = new HashSet<Cell>(anchors ?? new Cell[0]);
        }
        public bool Contains(Cell cell) { return solid.Contains(cell); }

        // The caller supplies every grid cell intersecting any character.
        public bool CanPlace(Cell anchor, Cell target, Cell[] occupied)
        {
            return occupied != null && solid.Contains(anchor) && anchor.Touches(target) &&
                   !solid.Contains(target) && Array.IndexOf(occupied,target) < 0;
        }

        internal void Attach(Cell target) { solid.Add(target); }
    }
}
