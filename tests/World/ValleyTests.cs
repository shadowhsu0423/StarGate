using System;
using System.IO;
using StarGate.World;
class ValleyTests
{
    static void Check(bool ok) { if (!ok) throw new Exception("Valley regression"); }
    static void Main()
    {
        var world = new Valley();
        Check(!world.Set(-33,1,0,1) && !world.Set(0,0,0,0) && !world.Set(64,2,3,2));
        int[] edges = {-32,-1,0,31,32,63};
        foreach (int x in edges)
            foreach (int z in edges)
            {
                byte prior = world.Get(x,1,z);
                Check(world.Set(x,1,z,0) && world.Set(x,1,z,prior));
            }
        Check(world.Count == 0);
        string path = Path.Combine("local", Guid.NewGuid().ToString("N") + ".test");
        world.Save(path);
        for (int x = -20; x < 20; x++)
            for (int z = 19; z < 44; z++) Check(world.Set(x,29,z,4));
        for (int i = 0; i < 20; i++)
        {
            world.Save(path);
            world = Valley.Load(path);
            Check(world.Count == 1000);
            for (int x = -20; x < 20; x++)
                for (int z = 19; z < 44; z++) Check(world.Get(x,29,z) == 4);
        }
        Check(Valley.Load(path + ".previous").Count == 1000);
        using (var file = File.OpenWrite(path)) file.SetLength(20);
        try { Valley.Load(path); throw new Exception("Truncated save accepted"); }
        catch (InvalidDataException) { Check(world.Count == 1000); }
        Console.WriteLine("PASS 36 seam reversals, 1000 edits x 20 reloads, backup and truncated save");
    }
}
