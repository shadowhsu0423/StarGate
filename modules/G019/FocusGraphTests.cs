using System;

namespace StarGate.Proposals.G019
{
    public static class FocusGraphTests
    {
        private static void Check(bool cond, string name)
        {
            if (!cond) throw new InvalidOperationException("FAIL: " + name);
        }

        public static int Main()
        {
            bool threw = false;
            try { new FocusGraph(0, 1); } catch (ArgumentOutOfRangeException) { threw = true; }
            Check(threw, "ctor-invalid-bounds");

            FocusGraph g = new FocusGraph(5, 2);
            Check(g.AddNode("ui.a", true) && g.AddNode("ui.b", false) && g.AddNode("ui.c", true), "add-main");
            Check(g.AddNode("ui.dlg1", true) && g.AddNode("ui.dlg2", true), "add-dialog");
            Check(!g.AddNode("ui.a", true) && !g.AddNode("", true) && !g.AddNode("ui.overflow", true), "add-dup-and-cap");
            Check(g.NodeCount == 5, "node-count");

            Check(g.Link("ui.a", FocusDir.Down, "ui.b") && g.Link("ui.b", FocusDir.Down, "ui.c"), "link-skip");
            Check(g.Link("ui.b", FocusDir.Right, "ui.b") && g.Link("ui.a", FocusDir.Right, "ui.b"), "link-cycle");
            Check(!g.Link("ui.a", (FocusDir)9, "ui.c") && !g.Link("ui.missing", FocusDir.Up, "ui.a"), "link-invalid");

            Check(!g.SetFocus("ui.b") && g.SetFocus("ui.a") && g.SetFocus("ui.a"), "focus-disabled-and-dup");
            Check(g.Move(FocusDir.Down) && g.CurrentId == "ui.c", "move-skip-disabled");
            Check(!g.Move(FocusDir.Down) && !g.Move(FocusDir.Down) && g.CurrentId == "ui.c", "move-deadend-dup");
            Check(g.SetFocus("ui.a") && !g.Move(FocusDir.Right) && g.CurrentId == "ui.a", "move-disabled-cycle");

            Check(g.SetFocus("ui.c") && g.PushDialog("dlg.1", "ui.dlg1") && g.CurrentId == "ui.dlg1", "dialog-push");
            Check(!g.PushDialog("dlg.1", "ui.dlg2") && g.DialogDepth == 1 && g.CurrentId == "ui.dlg1", "dialog-dup-no-partial");
            Check(!g.PushDialog("dlg.bad", "ui.b") && g.DialogDepth == 1 && g.CurrentId == "ui.dlg1", "dialog-disabled-no-partial");
            Check(g.PushDialog("dlg.2", "ui.dlg2") && g.DialogDepth == 2, "dialog-nested");
            Check(!g.PushDialog("dlg.3", "ui.a") && g.DialogDepth == 2 && g.CurrentId == "ui.dlg2", "dialog-cap-no-partial");

            Check(g.PopDialog() && g.CurrentId == "ui.dlg1" && g.DialogDepth == 1, "dialog-pop-nested");
            Check(g.PopDialog() && g.CurrentId == "ui.c" && g.DialogDepth == 0, "dialog-pop-restore");
            Check(!g.PopDialog() && !g.PopDialog() && g.CurrentId == "ui.c", "dialog-pop-empty-dup");

            Check(g.PushDialog("dlg.rec", "ui.dlg1") && g.SetEnabled("ui.c", false), "disable-saved-focus");
            Check(g.PopDialog() && g.CurrentId == "ui.a", "dialog-pop-fallback-enabled");
            Check(g.SetEnabled("ui.a", false) && g.CurrentId == "ui.dlg1", "disable-current-auto-recover");
            Console.WriteLine("PASS FocusGraphTests");
            return 0;
        }
    }
}
