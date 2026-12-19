using System;

namespace StarGate.Proposals.G032
{
    public enum SeedChannel { Terrain = 1, Biome = 2, Cave = 3, Resource = 4, Feature = 5 }

    public struct SeedStreamConfig
    {
        public readonly ulong WorldSeed;
        public readonly int ChunkSize;
        public readonly ulong StreamSalt;
        public SeedStreamConfig(ulong worldSeed, int chunkSize, ulong streamSalt)
        {
            WorldSeed = worldSeed;
            ChunkSize = chunkSize;
            StreamSalt = streamSalt;
        }
        public bool IsValid { get { return ChunkSize > 0; } }
    }

    public struct SeedCursor
    {
        public readonly ulong BaseSeed;
        public readonly ulong Step;
        public SeedCursor(ulong baseSeed, ulong step) { BaseSeed = baseSeed; Step = step; }
    }

    public static class SeedStream
    {
        public const int DefaultChunkSize = 32;
        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;

        public static SeedStreamConfig CreateDefaultConfig(ulong worldSeed)
        {
            return new SeedStreamConfig(worldSeed, DefaultChunkSize, 0x517CC1B727220A95UL);
        }

        public static ulong Mix64(ulong value)
        {
            unchecked
            {
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }

        public static bool TryDeriveChunkSeed(SeedStreamConfig config, SeedChannel channel, int chunkX, int chunkY, int chunkZ, out ulong seed)
        {
            if (!config.IsValid || channel < SeedChannel.Terrain || channel > SeedChannel.Feature) { seed = 0UL; return false; }
            unchecked
            {
                ulong h = Mix64(config.WorldSeed ^ config.StreamSalt);
                h = Mix64(h ^ ((ulong)(uint)channel * GoldenGamma));
                h = Mix64(h ^ ((ulong)(uint)chunkX + 0xD1B54A32D192ED03UL));
                h = Mix64(h ^ ((ulong)(uint)chunkY + 0x94D049BB133111EBUL));
                seed = Mix64(h ^ ((ulong)(uint)chunkZ + 0xBF58476D1CE4E5B9UL));
                return true;
            }
        }

        public static bool TryDeriveCellSeed(SeedStreamConfig config, SeedChannel channel, int chunkX, int chunkY, int chunkZ, int localX, int localY, int localZ, out ulong seed)
        {
            ulong chunkSeed;
            if (!TryDeriveChunkSeed(config, channel, chunkX, chunkY, chunkZ, out chunkSeed) ||
                localX < 0 || localX >= config.ChunkSize || localY < 0 || localY >= config.ChunkSize || localZ < 0 || localZ >= config.ChunkSize)
            {
                seed = 0UL;
                return false;
            }
            unchecked
            {
                ulong h = Mix64(chunkSeed ^ ((ulong)(uint)localX + GoldenGamma));
                h = Mix64(h ^ ((ulong)(uint)localY + 0xBF58476D1CE4E5B9UL));
                seed = Mix64(h ^ ((ulong)(uint)localZ + 0x94D049BB133111EBUL));
                return true;
            }
        }

        public static bool TryCreateCursor(SeedStreamConfig config, SeedChannel channel, int chunkX, int chunkY, int chunkZ, out SeedCursor cursor)
        {
            ulong seed;
            if (!TryDeriveChunkSeed(config, channel, chunkX, chunkY, chunkZ, out seed)) { cursor = new SeedCursor(0UL, 0UL); return false; }
            cursor = new SeedCursor(seed, 0UL);
            return true;
        }

        public static bool TrySampleBatch(SeedCursor cursor, int count, ulong[] buffer, int offset, out SeedCursor nextCursor)
        {
            if (buffer == null || count < 0 || offset < 0 || (long)offset + (long)count > buffer.Length || cursor.Step > ulong.MaxValue - (ulong)count)
            {
                nextCursor = cursor;
                return false;
            }
            unchecked
            {
                for (int i = 0; i < count; i++) buffer[offset + i] = Mix64(cursor.BaseSeed + (cursor.Step + (ulong)i) * GoldenGamma);
            }
            nextCursor = new SeedCursor(cursor.BaseSeed, cursor.Step + (ulong)count);
            return true;
        }

        public static double ToUnitDouble(ulong value) { return (value >> 11) * (1.0 / 9007199254740992.0); }
    }
}
