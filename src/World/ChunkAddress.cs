namespace StarGate.World
{
    public static class ChunkAddress
    {
        public const int Size = 32;

        // Arithmetic right shift implements floor division by 32, even below zero.
        public static int Chunk(int cell) { return cell >> 5; }
        public static int Local(int cell) { return cell & (Size - 1); }

        // Six bit mask for face neighbours. The edited chunk is always dirty.
        public static int DirtyFaces(int x, int y, int z)
        {
            return Ends(x) | (Ends(y) << 2) | (Ends(z) << 4);
        }

        private static int Ends(int cell)
        {
            int offset = Local(cell);
            return offset == 0 ? 1 : offset == Size - 1 ? 2 : 0;
        }
    }
}
