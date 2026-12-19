using System;

namespace StarGate.Proposals.G065
{
    public static class WaypointNameTests
    {
        private static int _failures;
        private static void Check(bool cond, string msg)
        {
            if (!cond) { _failures++; Console.Error.WriteLine("FAIL: " + msg); }
        }
        public static int Main()
        {
            WaypointRegistry reg = new WaypointRegistry(new WaypointConfig(3, 12, 5));
            Check(!reg.Add(0, "Bad", 0, 0, 0, true).Ok, "id<=0");
            Check(reg.Add(1, "   ", 0, 0, 0, true).Error == WaypointError.InvalidInput, "empty");
            Check(reg.Add(1, "1234567890123", 0, 0, 0, true).Error == WaypointError.InvalidInput, "tooLong");
            Check(reg.Count == 0, "noPartialWriteOnInvalid");
            WaypointResult r1 = reg.Add(1, " Camp ", 32, 64, -32, true);
            WaypointResult r2 = reg.Add(2, "camp", int.MinValue, 0, int.MaxValue, true);
            WaypointResult r3 = reg.Add(3, "Camp", 0, 1, 0, true);
            Check(r1.Ok && r1.Entry.Name == "Camp", "add1");
            Check(r2.Ok && r2.Entry.Name == "camp (2)", "dupName2");
            Check(r3.Ok && r3.Entry.Name == "Camp (3)", "dupName3");
            Check(reg.Add(1, "Other", 0, 0, 0, true).Error == WaypointError.DuplicateId, "dupId");
            Check(reg.Add(4, "Full", 0, 0, 0, true).Error == WaypointError.CapacityFull && reg.Count == 3, "capFull");
            Check(reg.Rename(1, "Camp").Entry.Name == "Camp", "renameSelf");
            Check(reg.Rename(2, "Outpost").Ok && reg.Rename(2, "Camp").Entry.Name == "Camp (2)", "renameCollide");
            Check(reg.Rename(1, "  ").Error == WaypointError.InvalidInput, "renameFail");
            WaypointEntry e1;
            Check(reg.TryGet(1, out e1) && e1.Name == "Camp", "renameNoPartialWrite");
            Check(reg.Rename(99, "Ghost").Error == WaypointError.NotFound, "renameNotFound");
            Check(reg.SetDestinationValidity(1, false).Ok && reg.SetDestinationValidity(1, false).Ok, "invalidateIdempotent");
            WaypointResult navBad = reg.Navigate(1);
            Check(!navBad.Ok && navBad.Error == WaypointError.InvalidDestination && navBad.Entry.Y == 64, "navInvalid");
            Check(reg.Rename(1, "Ruins").Ok && !reg.Navigate(1).Entry.DestinationValid, "renameKeepsInvalid");
            Check(reg.SetDestinationValidity(1, true).Ok && reg.Navigate(1).Ok, "recoverValid");
            Check(reg.Remove(3).Ok && reg.Remove(3).Error == WaypointError.NotFound && reg.Count == 2, "removeDup");
            Check(reg.Add(4, "Ruins", 1, 2, 3, true).Entry.Name == "Ruins (2)", "reuseSlot");
            WaypointRegistry smallSuffix = new WaypointRegistry(new WaypointConfig(5, 8, 2));
            Check(smallSuffix.Add(1, "Base", 0, 0, 0, true).Ok && smallSuffix.Add(2, "Base", 0, 0, 0, true).Entry.Name == "Base (2)", "sfx2");
            Check(smallSuffix.Add(3, "Base", 0, 0, 0, true).Error == WaypointError.NameOverflow && smallSuffix.Count == 2, "sfxOverflow");
            WaypointRegistry shortLen = new WaypointRegistry(new WaypointConfig(5, 4, 5));
            Check(shortLen.Add(1, "Home", 0, 0, 0, true).Ok, "short1");
            Check(shortLen.Add(2, "Home", 0, 0, 0, true).Error == WaypointError.NameOverflow && shortLen.Count == 1, "shortOverflow");
            WaypointRegistry defReg = new WaypointRegistry(default(WaypointConfig));
            Check(defReg.Add(1, "A", 0, 0, 0, true).Ok && defReg.Add(2, "B", 0, 0, 0, true).Error == WaypointError.CapacityFull, "defaultClamp");
            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
