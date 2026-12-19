using System;

namespace StarGate.Proposals.G067
{
    public static class ReservoirTests
    {
        private static int failures;

        private static void Check(bool cond, string name)
        {
            if (!cond)
            {
                failures++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        public static int Main()
        {
            ReservoirConfig cfg = new ReservoirConfig(100);
            DrainChannel[] ch = new DrainChannel[]
            {
                new DrainChannel(15, 1),
                new DrainChannel(50, 3),
                new DrainChannel(10, 0)
            };

            ReservoirState s0 = new ReservoirState(0, 0, false);
            StepResult r1 = Reservoir.Step(s0, cfg, ch, 1, 60);
            Check(r1.Status == StepStatus.Ok && r1.NextState.Stored == 60 && r1.UncontrolledSpill == 0, "normal fill");

            StepResult rExact = Reservoir.Step(r1.NextState, cfg, ch, 2, 40);
            Check(rExact.Status == StepStatus.Ok && rExact.NextState.Stored == 100 && rExact.UncontrolledSpill == 0, "exact cap");

            StepResult rDup = Reservoir.Step(rExact.NextState, cfg, ch, 2, 50);
            Check(rDup.Status == StepStatus.DuplicateIgnored && rDup.NextState.Stored == 100 && rDup.ChannelOutflows[0] == 0, "duplicate tick");

            StepResult rDrain = Reservoir.Step(rDup.NextState, cfg, ch, 3, 70);
            Check(rDrain.Status == StepStatus.Ok && rDrain.NextState.Stored == 100, "overflow cap");
            Check(rDrain.ChannelOutflows[0] == 15 && rDrain.ChannelOutflows[1] == 50 && rDrain.ChannelOutflows[2] == 0 && rDrain.UncontrolledSpill == 5, "drain cap+spill");

            StepResult rRem = Reservoir.Step(rDrain.NextState, cfg, new DrainChannel[] { new DrainChannel(10, 1), new DrainChannel(10, 1) }, 4, 3);
            Check(rRem.Status == StepStatus.Ok && rRem.ChannelOutflows[0] == 2 && rRem.ChannelOutflows[1] == 1 && rRem.UncontrolledSpill == 0, "remainder split");

            StepResult rNoCh = Reservoir.Step(rRem.NextState, cfg, new DrainChannel[0], 5, 12);
            Check(rNoCh.Status == StepStatus.Ok && rNoCh.UncontrolledSpill == 12, "no channels spill");

            ReservoirState beforeErr = rNoCh.NextState;
            Check(Reservoir.Step(beforeErr, new ReservoirConfig(0), ch, 6, 1).Status == StepStatus.InvalidConfig, "bad config");
            Check(Reservoir.Step(new ReservoirState(101, 5, true), cfg, ch, 6, 1).Status == StepStatus.InvalidState, "bad state");
            Check(Reservoir.Step(beforeErr, cfg, ch, 6, -1).Status == StepStatus.InvalidInput, "neg inflow");
            Check(Reservoir.Step(beforeErr, cfg, null, 6, 1).Status == StepStatus.InvalidInput, "null channels");
            Check(Reservoir.Step(beforeErr, cfg, ch, 4, 1).Status == StepStatus.InvalidTick, "old tick");
            StepResult rOv = Reservoir.Step(beforeErr, cfg, ch, 6, long.MaxValue);
            Check(rOv.Status == StepStatus.ArithmeticOverflow && rOv.NextState.Stored == beforeErr.Stored && rOv.NextState.LastTickId == beforeErr.LastTickId, "overflow no write");

            StepResult rRec = Reservoir.Step(rOv.NextState, cfg, ch, 6, 20);
            Check(rRec.Status == StepStatus.Ok && rRec.ChannelOutflows[0] == 5 && rRec.ChannelOutflows[1] == 15 && rRec.UncontrolledSpill == 0, "error recovery");

            Console.WriteLine(failures == 0 ? "PASS" : "FAILURES: " + failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
