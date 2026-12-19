using System;
using System.IO;
using StarGate.World;

namespace StarGate.Tests
{
    public static class EnvelopeTests
    {
        private static void Assert(bool c, string m) { if (!c) throw new Exception(m); }
        private static byte[] Clone(byte[] s) { var c = new byte[s.Length]; Buffer.BlockCopy(s, 0, c, 0, s.Length); return c; }
        private static void Expect<T>(Action act, string m) where T : Exception
        {
            try { act(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name + ": " + m);
        }

        public static int Main()
        {
            try
            {
                var empty = SaveEnvelope.Wrap(new byte[0]);
                Assert(SaveEnvelope.Unwrap(empty).Length == 0, "empty");
                var max = new byte[SaveEnvelope.MaxPayloadBytes];
                max[0] = 7; max[max.Length - 1] = 9;
                var maxOut = SaveEnvelope.Unwrap(SaveEnvelope.Wrap(max));
                Assert(maxOut.Length == max.Length && maxOut[0] == 7 && maxOut[max.Length - 1] == 9, "max");
                Expect<ArgumentOutOfRangeException>(() => SaveEnvelope.Wrap(new byte[SaveEnvelope.MaxPayloadBytes + 1]), "wrap over");
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(new byte[SaveEnvelope.MaxPayloadBytes + 37]), "unwrap over");
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(null), "null");
                var src = new byte[] { 1, 2, 3, 4 };
                var env = SaveEnvelope.Wrap(src);
                src[0] = 99;
                var out1 = SaveEnvelope.Unwrap(env);
                Assert(out1[0] == 1, "wrap immutability");
                out1[0] = 88;
                Assert(SaveEnvelope.Unwrap(env)[0] == 1, "unwrap immutability");
                var badPrefix = Clone(env); badPrefix[0] ^= 1;
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(badPrefix), "prefix");
                var badTail = Clone(env); badTail[badTail.Length - 1] ^= 1;
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(badTail), "tail");
                var badData = Clone(env); badData[4] ^= 1;
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(badData), "data");
                var trunc = new byte[env.Length - 1]; Buffer.BlockCopy(env, 0, trunc, 0, trunc.Length);
                Expect<InvalidDataException>(() => SaveEnvelope.Unwrap(trunc), "trunc");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
