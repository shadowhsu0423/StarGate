using System;

namespace StarGate.Proposals.G029
{
    public enum HaloError { None, NullProvider, CoordinateOverflow, InvalidChunkLength }
    public enum SampleStatus { Ok, MissingNeighbor, OutOfRange, NotInitialized }
    public delegate int[] ChunkProvider(int cx, int cy, int cz);

    public struct SampleResult
    {
        public readonly int Value;
        public readonly SampleStatus Status;
        public SampleResult(int value, SampleStatus status) { Value = value; Status = status; }
    }

    public sealed class BorderHaloCache
    {
        public const int DefaultChunkSize = 32;
        public const int DefaultHalo = 1;
        public const int MaxChunkSize = 64;

        private readonly int _chunkSize, _halo, _padded, _fallbackValue;
        private int[] _values;
        private byte[] _present;
        private bool _hasData;
        private int _originX, _originY, _originZ, _missingNeighbors;

        public int ChunkSize { get { return _chunkSize; } }
        public int Halo { get { return _halo; } }
        public int FallbackValue { get { return _fallbackValue; } }
        public bool HasData { get { return _hasData; } }
        public int OriginX { get { return _originX; } }
        public int OriginY { get { return _originY; } }
        public int OriginZ { get { return _originZ; } }
        public int MissingNeighbors { get { return _missingNeighbors; } }

        public BorderHaloCache(int chunkSize, int halo, int fallbackValue)
        {
            if (chunkSize < 1 || chunkSize > MaxChunkSize) throw new ArgumentOutOfRangeException("chunkSize");
            if (halo < 1 || halo > chunkSize) throw new ArgumentOutOfRangeException("halo");
            _chunkSize = chunkSize; _halo = halo; _padded = chunkSize + halo * 2; _fallbackValue = fallbackValue;
        }

        public static void FloorDivMod(int coord, int size, out int chunk, out int local)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException("size");
            long q = (long)coord / size, r = (long)coord % size;
            if (r < 0) { r += size; q -= 1; }
            chunk = (int)q; local = (int)r;
        }

        public static int ChunkIndex(int lx, int ly, int lz, int size) { return lx + size * (lz + size * ly); }

        public bool TryRebuild(int originX, int originY, int originZ, ChunkProvider provider, out HaloError error)
        {
            if (provider == null) { error = HaloError.NullProvider; return false; }
            if (originX == int.MinValue || originX == int.MaxValue || originY == int.MinValue || originY == int.MaxValue || originZ == int.MinValue || originZ == int.MaxValue)
            { error = HaloError.CoordinateOverflow; return false; }
            int expectedLen = _chunkSize * _chunkSize * _chunkSize, missing = 0;
            int[][] chunks = new int[27][];
            for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int[] c = provider(originX + dx, originY + dy, originZ + dz);
                        if (c == null) { missing++; }
                        else if (c.Length != expectedLen) { error = HaloError.InvalidChunkLength; return false; }
                        chunks[(dx + 1) + 3 * ((dz + 1) + 3 * (dy + 1))] = c;
                    }
            int total = _padded * _padded * _padded;
            int[] nextVals = new int[total];
            byte[] nextPres = new byte[total];
            for (int y = -_halo; y < _chunkSize + _halo; y++)
            {
                int dy, ny; FloorDivMod(y, _chunkSize, out dy, out ny);
                for (int z = -_halo; z < _chunkSize + _halo; z++)
                {
                    int dz, nz; FloorDivMod(z, _chunkSize, out dz, out nz);
                    for (int x = -_halo; x < _chunkSize + _halo; x++)
                    {
                        int dx, nx; FloorDivMod(x, _chunkSize, out dx, out nx);
                        int dst = (x + _halo) + _padded * ((z + _halo) + _padded * (y + _halo));
                        int[] src = chunks[(dx + 1) + 3 * ((dz + 1) + 3 * (dy + 1))];
                        if (src != null) { nextVals[dst] = src[ChunkIndex(nx, ny, nz, _chunkSize)]; nextPres[dst] = 1; }
                        else { nextVals[dst] = _fallbackValue; }
                    }
                }
            }
            _values = nextVals; _present = nextPres;
            _originX = originX; _originY = originY; _originZ = originZ;
            _missingNeighbors = missing; _hasData = true;
            error = HaloError.None;
            return true;
        }

        public SampleResult SampleLocal(int lx, int ly, int lz)
        {
            if (!_hasData) return new SampleResult(_fallbackValue, SampleStatus.NotInitialized);
            if (lx < -_halo || lx >= _chunkSize + _halo || ly < -_halo || ly >= _chunkSize + _halo || lz < -_halo || lz >= _chunkSize + _halo)
                return new SampleResult(_fallbackValue, SampleStatus.OutOfRange);
            int idx = (lx + _halo) + _padded * ((lz + _halo) + _padded * (ly + _halo));
            return new SampleResult(_values[idx], _present[idx] == 1 ? SampleStatus.Ok : SampleStatus.MissingNeighbor);
        }

        public SampleResult SampleWorld(int wx, int wy, int wz)
        {
            if (!_hasData) return new SampleResult(_fallbackValue, SampleStatus.NotInitialized);
            long lx = (long)wx - (long)_originX * _chunkSize;
            long ly = (long)wy - (long)_originY * _chunkSize;
            long lz = (long)wz - (long)_originZ * _chunkSize;
            if (lx < -_halo || lx >= _chunkSize + _halo || ly < -_halo || ly >= _chunkSize + _halo || lz < -_halo || lz >= _chunkSize + _halo)
                return new SampleResult(_fallbackValue, SampleStatus.OutOfRange);
            return SampleLocal((int)lx, (int)ly, (int)lz);
        }
    }
}
