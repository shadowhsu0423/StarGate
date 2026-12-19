using System;
using System.IO;
using System.Collections.Generic;

namespace StarGate.World
{
    // Finite P0 fixture: nine 32-cubed chunks. Generated cells never enter the save.
    public sealed class Valley
    {
        public const int Min = -32, Max = 64, Height = 32;
        public const byte Air = 0, Grass = 1, Clay = 2, Rock = 3, Copper = 4;
        const int Width = Max - Min;
        const int Format = 0x53470101; // SG, schema 1, generator 1
        readonly Dictionary<int, byte> edits = new Dictionary<int, byte>();
        readonly int[] surface = new int[Width * Width];

        public Valley()
        {
            for (int z = Min; z < Max; z++)
                for (int x = Min; x < Max; x++)
                {
                    double hills = 3 * Math.Sin(x * .14) + 2 * Math.Cos(z * .18)
                                 + 2 * Math.Sin((x + z) * .08);
                    double rim = Math.Max(0, Math.Max(Math.Abs(x - 16), Math.Abs(z - 16)) - 26);
                    surface[Index(x,z)] = 9 + (int)Math.Floor(hills + rim * .39);
                }
        }

        static int Index(int x, int z) { return x - Min + (z - Min) * Width; }
        public static bool Inside(int x, int y, int z)
        {
            return x >= Min && x < Max && z >= Min && z < Max && y >= 0 && y < Height;
        }

        byte Original(int x, int y, int z)
        {
            int depth = surface[Index(x,z)] - y;
            if (depth < 0) return Air;
            if (depth == 0) return Grass;
            if (depth < 3) return Clay;
            return ((x * 71 ^ z * 137 ^ y * 43) & 31) == 0 ? Copper : Rock;
        }

        public byte Get(int x, int y, int z)
        {
            if (!Inside(x,y,z)) return Air;
            byte value;
            return edits.TryGetValue(Index(x,z) * Height + y, out value) ? value : Original(x,y,z);
        }

        public bool Set(int x, int y, int z, byte value)
        {
            if (!Inside(x,y,z) || y == 0 || value > Copper || Get(x,y,z) == value) return false;
            int key = Index(x,z) * Height + y;
            if (value == Original(x,y,z)) edits.Remove(key);
            else edits[key] = value;
            return true;
        }

        public int Count { get { return edits.Count; } }

        public void Save(string path)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var data = new MemoryStream())
            using (var output = new BinaryWriter(data))
            {
                output.Write(Format);
                output.Write(edits.Count);
                foreach (var pair in edits) { output.Write(pair.Key); output.Write(pair.Value); }
                output.Flush();
                byte[] bytes = SaveEnvelope.Wrap(data.ToArray());
                using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
            }
            Load(tmp);
            if (File.Exists(path)) File.Replace(tmp, path, path + ".previous");
            else File.Move(tmp, path);
        }

        public static Valley Load(string path)
        {
            var result = new Valley();
            byte[] payload;
            using (var file = File.OpenRead(path))
            {
                if (file.Length > 2097152 + 36) throw new InvalidDataException("Oversized save");
                using (var reader = new BinaryReader(file))
                    payload = SaveEnvelope.Unwrap(reader.ReadBytes((int)file.Length));
            }
            using (var input = new BinaryReader(new MemoryStream(payload)))
            {
                if (input.ReadInt32() != Format) throw new InvalidDataException("Unknown version");
                int count = input.ReadInt32();
                if (count < 0 || count > Width * Width * Height || input.BaseStream.Length != 8L + 5L * count)
                    throw new InvalidDataException("Invalid size");
                for (int i = 0; i < count; i++)
                {
                    int key = input.ReadInt32();
                    byte value = input.ReadByte();
                    if (key < 0 || key >= Width * Width * Height || result.edits.ContainsKey(key) ||
                        !result.Set(key / Height % Width + Min, key % Height, key / Height / Width + Min, value)
                        || !result.edits.ContainsKey(key)) throw new InvalidDataException("Invalid edit");
                }
            }
            return result;
        }
    }
}
