using System;
using System.IO;
using StarGate.World;

public static class CorruptionTests
{
    private const int Magic = 0x53470101;

    public static int Main()
    {
        string dir = Path.Combine("local", "corruption-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        int failed = 0;
        try
        {
            string validPath = Path.Combine(dir, "valid.bin");
            Valley w = new Valley();
            if (!w.Set(0, 29, 0, 2)) throw new Exception("Valid Set failed.");
            w.Save(validPath);
            Valley loaded = Valley.Load(validPath);
            if (loaded.Count != 1 || loaded.Get(0, 29, 0) != 2) throw new Exception("Valid load mismatch.");
            Console.WriteLine("PASS: valid_control");

            int k0 = MakeKey(0, 29, 0);
            failed += CheckReject("bad_magic", Write(dir, "bad_magic.bin", Build(0x53470102, 0, null, null)));
            failed += CheckReject("truncated", Write(dir, "truncated.bin", Build(Magic, 1, null, null)));
            failed += CheckReject("neg_count", Write(dir, "neg_count.bin", Build(Magic, -1, null, null)));
            byte[] validBytes = File.ReadAllBytes(validPath);
            byte[] trailing = new byte[validBytes.Length + 1];
            Buffer.BlockCopy(validBytes, 0, trailing, 0, validBytes.Length);
            failed += CheckReject("trailing_byte", Write(dir, "trailing.bin", trailing));
            failed += CheckReject("key_oob", Write(dir, "key_oob.bin", Build(Magic, 1, new[] { 96 * 96 * 32 }, new byte[] { 2 })));
            failed += CheckReject("dup_key", Write(dir, "dup_key.bin", Build(Magic, 2, new[] { k0, k0 }, new byte[] { 2, 3 })));
            failed += CheckReject("val_oob", Write(dir, "val_oob.bin", Build(Magic, 1, new[] { k0 }, new byte[] { 9 })));
            failed += CheckReject("bedrock_y0", Write(dir, "bedrock.bin", Build(Magic, 1, new[] { MakeKey(0, 0, 0) }, new byte[] { 2 })));

            byte[] flipped = (byte[])validBytes.Clone();
            flipped[flipped.Length - 1] = (byte)(flipped[flipped.Length - 1] ^ 1);
            Valley silent = Valley.Load(Write(dir, "bitflip_risk.bin", flipped));
            if (silent.Count != 1 || silent.Get(0, 29, 0) != 3) throw new Exception("Bit-flip check mismatch.");
            Console.WriteLine("RISK: in_range_bitflip loaded silently (2 -> 3); unblocked without checksum.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex.Message);
            return 1;
        }
        return failed == 0 ? 0 : 1;
    }

    private static int MakeKey(int x, int y, int z)
    {
        return ((z + 32) * 96 + (x + 32)) * 32 + y;
    }

    private static string Write(string dir, string name, byte[] data)
    {
        string p = Path.Combine(dir, name);
        File.WriteAllBytes(p, data);
        return p;
    }

    private static byte[] Build(int magic, int count, int[] keys, byte[] vals)
    {
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write(magic);
            bw.Write(count);
            for (int i = 0; keys != null && i < keys.Length; i++)
            {
                bw.Write(keys[i]);
                bw.Write(vals[i]);
            }
            return ms.ToArray();
        }
    }

    private static int CheckReject(string name, string path)
    {
        try { Valley.Load(path); Console.Error.WriteLine("FAIL: " + name + " not rejected."); return 1; }
        catch (InvalidDataException) { Console.WriteLine("PASS: " + name); return 0; }
        catch (EndOfStreamException) { Console.WriteLine("PASS: " + name); return 0; }
    }
}
