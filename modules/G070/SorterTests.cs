using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G070
{
    public static class SorterTests
    {
        private static int _failures;
        private static void Assert(bool cond, string name) { if (!cond) { _failures++; Console.Error.WriteLine("FAIL: " + name); } }

        public static int Main()
        {
            Dictionary<string, string> rules = new Dictionary<string, string>(StringComparer.Ordinal);
            rules["item.ore"] = "out.ore";
            rules["item.loop"] = "sorter.a";
            rules["item.missing"] = "out.missing";
            SorterConfig cfg = new SorterConfig("sorter.a", "out.default", true, 3, rules);
            OutputSlot[] slots = new OutputSlot[] { new OutputSlot("out.ore", 10, 8), new OutputSlot("out.default", 5, 0) };
            ItemSorter sorter = new ItemSorter(cfg, slots);

            SortResult r1 = sorter.Route(new SortRequest("req.1", "item.ore", 2, null));
            Assert(r1.Status == SortStatus.Routed && r1.TargetOutputId == "out.ore" && sorter.GetOutput("out.ore").Used == 10, "normal");
            SortResult r2 = sorter.Route(new SortRequest("req.1", "item.ore", 2, null));
            Assert(r2.Status == SortStatus.DuplicateRequest && sorter.GetOutput("out.ore").Used == 10, "duplicate");
            SortResult r3 = sorter.Route(new SortRequest("req.2", "item.wood", 3, null));
            Assert(r3.Status == SortStatus.RoutedToDefault && r3.TargetOutputId == "out.default" && sorter.GetOutput("out.default").Used == 3, "default");
            SortResult r4 = sorter.Route(new SortRequest("req.3", "item.ore", 2, null));
            Assert(r4.Status == SortStatus.RoutedToDefault && sorter.GetOutput("out.default").Used == 5, "full_fallback");
            SortResult r5 = sorter.Route(new SortRequest("req.4", "item.ore", 1, null));
            Assert(r5.Status == SortStatus.OutputFull && sorter.GetOutput("out.ore").Used == 10 && sorter.GetOutput("out.default").Used == 5, "all_full_atomic");

            Assert(sorter.SetOutput(new OutputSlot("out.ore", 10, 0)), "reset_slot");
            SortResult r6 = sorter.Route(new SortRequest("req.4", "item.ore", 4, null));
            Assert(r6.Status == SortStatus.Routed && sorter.GetOutput("out.ore").Used == 4, "error_recovery");

            Assert(sorter.Route(new SortRequest("req.5", "item.ore", 0, null)).Status == SortStatus.InvalidInput, "zero_amount");
            Assert(sorter.Route(new SortRequest("req.6", "", 1, null)).Status == SortStatus.InvalidInput, "empty_item");
            Assert(sorter.Route(new SortRequest("req.7", "item.loop", 1, null)).Status == SortStatus.CycleDetected, "self_cycle");
            Assert(sorter.Route(new SortRequest("req.8", "item.ore", 1, new string[] { "out.ore" })).Status == SortStatus.CycleDetected, "visited_target_cycle");
            Assert(sorter.Route(new SortRequest("req.9", "item.ore", 1, new string[] { "n1", "n2", "n3" })).Status == SortStatus.CycleDetected, "max_hops_cycle");
            Assert(sorter.Route(new SortRequest("req.10", "item.missing", 1, null)).Status == SortStatus.OutputNotFound, "missing_output");

            ItemSorter maxSorter = new ItemSorter(cfg, new OutputSlot[] { new OutputSlot("out.ore", int.MaxValue, int.MaxValue - 2), new OutputSlot("out.default", int.MaxValue, int.MaxValue) });
            SortResult rMax = maxSorter.Route(new SortRequest("req.max", "item.ore", 5, null));
            Assert(rMax.Status == SortStatus.OutputFull && maxSorter.GetOutput("out.ore").Used == int.MaxValue - 2, "int_overflow_guard");

            Console.WriteLine(_failures == 0 ? "PASS" : "FAILURES: " + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
