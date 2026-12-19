using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G035
{
    public enum ExtractStatus { Ok, Duplicate, Depleted, NoVein, InvalidRequest }

    public sealed class VeinConfig
    {
        public readonly int Seed, ChunkSize, SpawnChancePercent, MinRadius, MaxRadius, MinY, MaxY, BaseYield;
        private readonly string[] _keys;

        public VeinConfig(int seed, int chunkSize, int spawnChancePercent, int minRadius, int maxRadius, int minY, int maxY, int baseYield, string[] resourceKeys)
        {
            if (chunkSize <= 0 || chunkSize > 1024) throw new ArgumentOutOfRangeException("chunkSize");
            if (spawnChancePercent < 0 || spawnChancePercent > 100) throw new ArgumentOutOfRangeException("spawnChancePercent");
            if (minRadius < 0 || maxRadius < minRadius || maxRadius > chunkSize) throw new ArgumentOutOfRangeException("maxRadius");
            if (minY > maxY) throw new ArgumentOutOfRangeException("minY");
            if (baseYield <= 0) throw new ArgumentOutOfRangeException("baseYield");
            if (resourceKeys == null || resourceKeys.Length == 0) throw new ArgumentException("resourceKeys");
            _keys = new string[resourceKeys.Length];
            for (int i = 0; i < resourceKeys.Length; i++)
            {
                if (string.IsNullOrEmpty(resourceKeys[i])) throw new ArgumentException("resourceKeys");
                _keys[i] = resourceKeys[i];
            }
            Seed = seed; ChunkSize = chunkSize; SpawnChancePercent = spawnChancePercent;
            MinRadius = minRadius; MaxRadius = maxRadius; MinY = minY; MaxY = maxY; BaseYield = baseYield;
        }

        public int ResourceKeyCount { get { return _keys.Length; } }
        public string GetResourceKey(int index) { return _keys[index]; }
    }

    public struct VeinSample
    {
        public readonly bool HasVein;
        public readonly long VeinId, OriginChunkX, OriginChunkZ;
        public readonly string ResourceKey;
        public readonly int InitialYield;
        public VeinSample(bool hasVein, long veinId, string resourceKey, int initialYield, long originChunkX, long originChunkZ)
        {
            HasVein = hasVein; VeinId = veinId; ResourceKey = resourceKey;
            InitialYield = initialYield; OriginChunkX = originChunkX; OriginChunkZ = originChunkZ;
        }
    }

    public static class VeinGenerator
    {
        public static long FloorDiv(int value, int divisor)
        {
            if (divisor <= 0) throw new ArgumentOutOfRangeException("divisor");
            long v = value, d = divisor, q = v / d, r = v % d;
            return (r != 0 && r < 0) ? q - 1 : q;
        }

        private static ulong Mix(ulong z) { unchecked { z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL; z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL; return z ^ (z >> 31); } }

        public static VeinSample Sample(VeinConfig config, int wx, int wy, int wz)
        {
            if (config == null) throw new ArgumentNullException("config");
            long cx = FloorDiv(wx, config.ChunkSize), cz = FloorDiv(wz, config.ChunkSize), bestD2 = long.MaxValue;
            bool found = false;
            VeinSample best = new VeinSample(false, 0, null, 0, 0, 0);
            ulong ySpan = (ulong)((long)config.MaxY - (long)config.MinY) + 1UL;
            ulong rSpan = (ulong)((long)config.MaxRadius - (long)config.MinRadius) + 1UL;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    long ncx = cx + dx, ncz = cz + dz;
                    ulong h = unchecked(Mix((ulong)config.Seed ^ Mix((ulong)ncx * 0x9e3779b97f4a7c15UL ^ Mix((ulong)ncz))));
                    if ((int)(h % 100UL) >= config.SpawnChancePercent) continue;
                    long vx = ncx * config.ChunkSize + (long)(Mix(unchecked(h + 1UL)) % (ulong)config.ChunkSize);
                    long vz = ncz * config.ChunkSize + (long)(Mix(unchecked(h + 2UL)) % (ulong)config.ChunkSize);
                    long vy = (long)config.MinY + (long)(Mix(unchecked(h + 3UL)) % ySpan);
                    long r = (long)config.MinRadius + (long)(Mix(unchecked(h + 4UL)) % rSpan);
                    long ox = (long)wx - vx, oy = (long)wy - vy, oz = (long)wz - vz;
                    if (ox < -r || ox > r || oy < -r || oy > r || oz < -r || oz > r) continue;
                    long d2 = ox * ox + oy * oy + oz * oz;
                    if (d2 > r * r) continue;
                    long id = (long)(h & 0x7fffffffffffffffUL); if (id == 0) id = 1;
                    if (!found || d2 < bestD2 || (d2 == bestD2 && id < best.VeinId))
                    {
                        found = true; bestD2 = d2;
                        string key = config.GetResourceKey((int)(Mix(unchecked(h + 5UL)) % (ulong)config.ResourceKeyCount));
                        best = new VeinSample(true, id, key, config.BaseYield, ncx, ncz);
                    }
                }
            return best;
        }
    }

    public sealed class VeinLedger
    {
        private readonly VeinConfig _config;
        private readonly Dictionary<long, int> _remaining = new Dictionary<long, int>();
        private readonly HashSet<long> _appliedOps = new HashSet<long>();
        public VeinLedger(VeinConfig config) { if (config == null) throw new ArgumentNullException("config"); _config = config; }

        public int GetRemaining(int wx, int wy, int wz)
        {
            VeinSample s = VeinGenerator.Sample(_config, wx, wy, wz);
            int rem; return !s.HasVein ? 0 : (_remaining.TryGetValue(s.VeinId, out rem) ? rem : s.InitialYield);
        }

        public ExtractStatus TryExtract(int wx, int wy, int wz, int requested, long opId, out int extracted, out int remaining)
        {
            extracted = 0; remaining = 0;
            if (requested <= 0 || opId <= 0) return ExtractStatus.InvalidRequest;
            VeinSample s = VeinGenerator.Sample(_config, wx, wy, wz);
            if (!s.HasVein) return ExtractStatus.NoVein;
            int cur; if (!_remaining.TryGetValue(s.VeinId, out cur)) cur = s.InitialYield;
            remaining = cur;
            if (_appliedOps.Contains(opId)) return ExtractStatus.Duplicate;
            if (cur <= 0) return ExtractStatus.Depleted;
            int take = requested < cur ? requested : cur;
            _remaining[s.VeinId] = cur - take;
            _appliedOps.Add(opId);
            extracted = take; remaining = cur - take;
            return ExtractStatus.Ok;
        }
    }
}
