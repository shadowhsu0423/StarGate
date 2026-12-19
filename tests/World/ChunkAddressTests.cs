using System;
using StarGate.World;
class ChunkAddressTests
{
    static void Verify(int cell)
    {
        int local = ChunkAddress.Local(cell);
        if (local < 0 || local >= 32 || 32L * ChunkAddress.Chunk(cell) + local != cell)
            throw new Exception("Round trip failed " + cell);
    }
    static void Main()
    {
        for (int i = -4096; i <= 4096; i++) Verify(i);
        Verify(int.MinValue);
        Verify(int.MaxValue);
        if (ChunkAddress.DirtyFaces(-1, 32, -32) != 22 ||
            ChunkAddress.DirtyFaces(0, -1, 31) != 41 ||
            ChunkAddress.DirtyFaces(1, 2, 30) != 0)
            throw new Exception("Unexpected neighbour");
        Console.WriteLine("PASS 8195 coordinates, 3 face masks");
    }
}
