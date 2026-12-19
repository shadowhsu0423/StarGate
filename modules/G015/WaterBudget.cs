using System;

namespace StarGate.Proposals.WaterBudget
{
    public sealed class WaterBudgetConfig
    {
        public int SizeX { get; private set; }
        public int SizeY { get; private set; }
        public int SizeZ { get; private set; }
        public int MaxWaterPerCell { get; private set; }
        public int MaxVerticalFlow { get; private set; }
        public int MaxLateralFlow { get; private set; }
        public int MaxStepsPerCall { get; private set; }

        public WaterBudgetConfig(int sizeX, int sizeY, int sizeZ,
            int maxWaterPerCell, int maxVerticalFlow, int maxLateralFlow, int maxStepsPerCall)
        {
            if (sizeX < 1 || sizeX > 64 || sizeY < 1 || sizeY > 64 || sizeZ < 1 || sizeZ > 64)
                throw new ArgumentOutOfRangeException("size");
            if (maxWaterPerCell < 1 || maxWaterPerCell > 1000000)
                throw new ArgumentOutOfRangeException("maxWaterPerCell");
            if (maxVerticalFlow < 1 || maxVerticalFlow > maxWaterPerCell)
                throw new ArgumentOutOfRangeException("maxVerticalFlow");
            if (maxLateralFlow < 1 || maxLateralFlow > maxWaterPerCell)
                throw new ArgumentOutOfRangeException("maxLateralFlow");
            if (maxStepsPerCall < 1 || maxStepsPerCall > 1024)
                throw new ArgumentOutOfRangeException("maxStepsPerCall");
            SizeX = sizeX; SizeY = sizeY; SizeZ = sizeZ;
            MaxWaterPerCell = maxWaterPerCell;
            MaxVerticalFlow = maxVerticalFlow;
            MaxLateralFlow = maxLateralFlow;
            MaxStepsPerCall = maxStepsPerCall;
        }

        public static WaterBudgetConfig CreateDefault()
        {
            return new WaterBudgetConfig(32, 32, 32, 1000, 1000, 1000, 64);
        }
    }

    public sealed class WaterBudgetGrid
    {
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dz = { 0, 0, 1, -1 };
        private readonly WaterBudgetConfig _cfg;
        private readonly bool[] _solid;
        private int[] _current;
        private int[] _next;

        public WaterBudgetConfig Config { get { return _cfg; } }

        public WaterBudgetGrid(WaterBudgetConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _cfg = config;
            int total = config.SizeX * config.SizeY * config.SizeZ;
            _solid = new bool[total];
            _current = new int[total];
            _next = new int[total];
        }

        private int Index(int x, int y, int z)
        {
            if (x < 0 || x >= _cfg.SizeX || y < 0 || y >= _cfg.SizeY || z < 0 || z >= _cfg.SizeZ)
                throw new ArgumentOutOfRangeException("coord");
            return (y * _cfg.SizeZ + z) * _cfg.SizeX + x;
        }

        public void SetSolid(int x, int y, int z, bool isSolid)
        {
            int idx = Index(x, y, z);
            if (isSolid && _current[idx] > 0) throw new InvalidOperationException("Cell has water.");
            _solid[idx] = isSolid;
        }

        public void SetWater(int x, int y, int z, int amount)
        {
            int idx = Index(x, y, z);
            if (amount < 0 || amount > _cfg.MaxWaterPerCell) throw new ArgumentOutOfRangeException("amount");
            if (_solid[idx] && amount > 0) throw new InvalidOperationException("Cell is solid.");
            _current[idx] = amount;
        }

        public int GetWater(int x, int y, int z) { return _current[Index(x, y, z)]; }
        public bool IsSolid(int x, int y, int z) { return _solid[Index(x, y, z)]; }

        public long TotalWater()
        {
            long sum = 0;
            for (int i = 0; i < _current.Length; i++) sum += _current[i];
            return sum;
        }

        public void Step(int steps)
        {
            if (steps < 1 || steps > _cfg.MaxStepsPerCall) throw new ArgumentOutOfRangeException("steps");
            for (int s = 0; s < steps; s++) StepOnce();
        }

        private void StepOnce()
        {
            Array.Copy(_current, _next, _current.Length);
            int sx = _cfg.SizeX, sy = _cfg.SizeY, sz = _cfg.SizeZ;
            int cap = _cfg.MaxWaterPerCell, vMax = _cfg.MaxVerticalFlow, lMax = _cfg.MaxLateralFlow;
            for (int y = 1; y < sy; y++)
                for (int z = 0; z < sz; z++)
                    for (int x = 0; x < sx; x++)
                    {
                        int idx = (y * sz + z) * sx + x;
                        int below = ((y - 1) * sz + z) * sx + x;
                        if (_solid[idx] || _solid[below] || _current[idx] <= 0) continue;
                        int move = Math.Min(Math.Min(_current[idx], _next[idx]), Math.Min(cap - _next[below], vMax));
                        if (move > 0) { _next[idx] -= move; _next[below] += move; }
                    }
            for (int y = 0; y < sy; y++)
                for (int z = 0; z < sz; z++)
                    for (int x = 0; x < sx; x++)
                    {
                        int idx = (y * sz + z) * sx + x;
                        if (_solid[idx] || _next[idx] < 2) continue;
                        // Water still falling through an open column cannot fan out midair.
                        int below = idx - sx * sz;
                        if (y > 0 && !_solid[below] && _next[below] < cap) continue;
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x + Dx[d], nz = z + Dz[d];
                            if (nx < 0 || nx >= sx || nz < 0 || nz >= sz) continue;
                            int nIdx = (y * sz + nz) * sx + nx;
                            if (_solid[nIdx]) continue;
                            int diff = _next[idx] - _next[nIdx];
                            if (diff < 2) continue;
                            int move = Math.Min(diff / 2, Math.Min(cap - _next[nIdx], lMax));
                            if (move > 0) { _next[idx] -= move; _next[nIdx] += move; }
                        }
                    }
            int[] tmp = _current; _current = _next; _next = tmp;
        }
    }
}
