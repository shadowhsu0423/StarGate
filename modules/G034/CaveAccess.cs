using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G034
{
    public enum CaveCell : byte { Solid = 0, Open = 1, Breakable = 2, Exit = 3 }
    public enum AccessStatus { Invalid = 0, DirectExit = 1, BreakableExit = 2, Sealed = 3 }

    public struct CaveConfig
    {
        public const int DefaultChunkSize = 32;
        public const int DefaultMaxVolume = 32768;
        public readonly int SizeX, SizeY, SizeZ, MaxBreaks;

        public CaveConfig(int sizeX, int sizeY, int sizeZ, int maxBreaks)
        {
            SizeX = sizeX; SizeY = sizeY; SizeZ = sizeZ; MaxBreaks = maxBreaks;
        }
    }

    public struct AccessResult
    {
        public readonly AccessStatus Status;
        public readonly int BreaksUsed, Steps, ExitIndex, VisitedCount;

        public AccessResult(AccessStatus status, int breaksUsed, int steps, int exitIndex, int visitedCount)
        {
            Status = status; BreaksUsed = breaksUsed; Steps = steps; ExitIndex = exitIndex; VisitedCount = visitedCount;
        }

        public static AccessResult Invalid() { return new AccessResult(AccessStatus.Invalid, -1, -1, -1, 0); }
    }

    public sealed class CaveAccessVerifier
    {
        private static readonly int[] Dx = { 1, -1, 0, 0, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 0, 0 };
        private static readonly int[] Dz = { 0, 0, 0, 0, 1, -1 };
        private CaveConfig config;
        private CaveCell[] grid;
        private AccessResult lastResult;
        private bool initialized;

        public bool IsInitialized { get { return initialized; } }
        public AccessResult LastResult { get { return lastResult; } }

        public bool TryLoad(CaveConfig cfg, CaveCell[] cells)
        {
            if (cfg.SizeX <= 0 || cfg.SizeY <= 0 || cfg.SizeZ <= 0 || cfg.MaxBreaks < 0 || cells == null) return false;
            if (cfg.SizeX > CaveConfig.DefaultMaxVolume || cfg.SizeY > CaveConfig.DefaultMaxVolume || cfg.SizeZ > CaveConfig.DefaultMaxVolume) return false;
            long vol = (long)cfg.SizeX * cfg.SizeY * cfg.SizeZ;
            if (vol <= 0 || vol > CaveConfig.DefaultMaxVolume || cells.Length != (int)vol) return false;
            CaveCell[] copy = new CaveCell[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                if ((byte)cells[i] > (byte)CaveCell.Exit) return false;
                copy[i] = cells[i];
            }
            config = cfg; grid = copy;
            lastResult = AccessResult.Invalid(); initialized = true;
            return true;
        }

        public bool TryPatchCells(int[] indices, CaveCell[] values)
        {
            if (!initialized || indices == null || values == null || indices.Length != values.Length) return false;
            for (int i = 0; i < indices.Length; i++)
            {
                if (indices[i] < 0 || indices[i] >= grid.Length || (byte)values[i] > (byte)CaveCell.Exit) return false;
            }
            for (int i = 0; i < indices.Length; i++) grid[indices[i]] = values[i];
            return true;
        }

        public int ToIndex(int x, int y, int z)
        {
            if (!initialized || x < 0 || y < 0 || z < 0 || x >= config.SizeX || y >= config.SizeY || z >= config.SizeZ) return -1;
            return (y * config.SizeZ + z) * config.SizeX + x;
        }

        public bool TryEvaluate(int startX, int startY, int startZ, out AccessResult result)
        {
            result = AccessResult.Invalid();
            int start = ToIndex(startX, startY, startZ);
            if (start < 0 || (grid[start] != CaveCell.Open && grid[start] != CaveCell.Exit)) return false;
            int len = grid.Length, sx = config.SizeX, sy = config.SizeY, sz = config.SizeZ, visited = 0;
            int maxBreaks = config.MaxBreaks > len ? len : config.MaxBreaks;
            int[] best = new int[len], steps = new int[len];
            for (int i = 0; i < len; i++) best[i] = int.MaxValue;
            Queue<int> qCurr = new Queue<int>(), qNext = new Queue<int>();
            best[start] = 0; qCurr.Enqueue(start);
            for (int b = 0; b <= maxBreaks && qCurr.Count > 0; b++)
            {
                while (qCurr.Count > 0)
                {
                    int idx = qCurr.Dequeue();
                    if (best[idx] != b) continue;
                    visited++;
                    if (grid[idx] == CaveCell.Exit)
                    {
                        result = new AccessResult(b == 0 ? AccessStatus.DirectExit : AccessStatus.BreakableExit, b, steps[idx], idx, visited);
                        lastResult = result;
                        return true;
                    }
                    int x = idx % sx, rem = idx / sx, z = rem % sz, y = rem / sz;
                    for (int d = 0; d < 6; d++)
                    {
                        int nx = x + Dx[d], ny = y + Dy[d], nz = z + Dz[d];
                        if (nx < 0 || ny < 0 || nz < 0 || nx >= sx || ny >= sy || nz >= sz) continue;
                        int nIdx = (ny * sz + nz) * sx + nx;
                        CaveCell c = grid[nIdx];
                        if (c == CaveCell.Solid) continue;
                        int nb = c == CaveCell.Breakable ? b + 1 : b;
                        if (nb > maxBreaks || nb >= best[nIdx]) continue;
                        best[nIdx] = nb;
                        steps[nIdx] = steps[idx] + 1;
                        (nb == b ? qCurr : qNext).Enqueue(nIdx);
                    }
                }
                Queue<int> tmp = qCurr; qCurr = qNext; qNext = tmp;
            }
            result = new AccessResult(AccessStatus.Sealed, -1, -1, -1, visited);
            lastResult = result;
            return true;
        }
    }
}
