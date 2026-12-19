using System;
using System.IO;
using System.Security.Cryptography;

namespace StarGate.World
{
    public static class SaveEnvelope
    {
        public const int MaxPayloadBytes = 2 * 1024 * 1024;
        private static readonly byte[] Magic = { (byte)'S', (byte)'G', (byte)'0', (byte)'2' };

        public static byte[] Wrap(byte[] data)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (data.Length > MaxPayloadBytes) throw new ArgumentOutOfRangeException("data");
            byte[] hash;
            using (var sha = SHA256.Create()) { hash = sha.ComputeHash(data); }
            var output = new byte[4 + data.Length + 32];
            Buffer.BlockCopy(Magic, 0, output, 0, 4);
            Buffer.BlockCopy(data, 0, output, 4, data.Length);
            Buffer.BlockCopy(hash, 0, output, 4 + data.Length, 32);
            return output;
        }

        public static byte[] Unwrap(byte[] file)
        {
            if (file == null || file.Length < 36 || file.Length > 4 + MaxPayloadBytes + 32)
                throw new InvalidDataException("Invalid envelope size.");
            for (int i = 0; i < 4; i++)
                if (file[i] != Magic[i]) throw new InvalidDataException("Invalid prefix.");
            int len = file.Length - 36;
            var payload = new byte[len];
            Buffer.BlockCopy(file, 4, payload, 0, len);
            byte[] hash;
            using (var sha = SHA256.Create()) { hash = sha.ComputeHash(payload); }
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= file[4 + len + i] ^ hash[i];
            if (diff != 0) throw new InvalidDataException("Checksum mismatch.");
            return payload;
        }
    }
}
