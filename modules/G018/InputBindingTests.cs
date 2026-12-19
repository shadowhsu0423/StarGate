using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G018
{
    public static class InputBindingTests
    {
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (!cond) { _failed++; Console.Error.WriteLine("FAIL: " + name); }
        }

        public static int Main()
        {
            Dictionary<string, string> defs = new Dictionary<string, string>
            {
                { "action.move_forward", "kb.w" },
                { "action.jump", "kb.space" },
                { "action.interact", "pad.south" }
            };

            // Boundary & config validation
            Assert(InputBindingState.Create(null, 4).Error == BindingError.InvalidConfig, "null_defaults");
            Assert(InputBindingState.Create(defs, 0).Error == BindingError.InvalidConfig, "zero_limit");
            Assert(InputBindingState.Create(defs, 2).Error == BindingError.LimitExceeded, "limit_exceeded");
            Assert(InputBindingState.Create(new Dictionary<string, string>(), 1).Success, "empty_ok");
            Dictionary<string, string> dup = new Dictionary<string, string> { { "action.a", "kb.x" }, { "action.b", "kb.x" } };
            Assert(InputBindingState.Create(dup, 4).Error == BindingError.DuplicateConflict, "dup_default");
            Dictionary<string, string> bad = new Dictionary<string, string> { { "action.a", new string('k', 65) } };
            Assert(InputBindingState.Create(bad, 4).Error == BindingError.InvalidInput, "long_key");

            // Normal rebind & repeated input (idempotent)
            BindingResult init = InputBindingState.Create(defs, 8);
            Assert(init.Success && init.State.Count == 3, "create_ok");
            InputBindingState s0 = init.State;
            BindingResult r1 = s0.Rebind("action.jump", "mouse.left", ConflictPolicy.Reject);
            Assert(r1.Success && r1.State.GetInput("action.jump") == "mouse.left" && s0.GetInput("action.jump") == "kb.space", "rebind_normal");
            BindingResult rDup = r1.State.Rebind("action.jump", "mouse.left", ConflictPolicy.Reject);
            Assert(rDup.Success && object.ReferenceEquals(rDup.State, r1.State), "repeat_idempotent");

            // Same-key conflict: Reject, Swap, UnbindExisting
            BindingResult rej = r1.State.Rebind("action.move_forward", "mouse.left", ConflictPolicy.Reject);
            Assert(!rej.Success && rej.Error == BindingError.DuplicateConflict && rej.ConflictingAction == "action.jump", "conflict_reject");
            Assert(rej.State.GetInput("action.move_forward") == "kb.w" && rej.State.GetInput("action.jump") == "mouse.left", "no_partial_write");
            BindingResult swp = r1.State.Rebind("action.move_forward", "mouse.left", ConflictPolicy.Swap);
            Assert(swp.Success && swp.State.GetInput("action.move_forward") == "mouse.left" && swp.State.GetInput("action.jump") == "kb.w", "conflict_swap");
            BindingResult unb = swp.State.Rebind("action.interact", "kb.w", ConflictPolicy.UnbindExisting);
            Assert(unb.Success && unb.State.GetInput("action.interact") == "kb.w" && unb.State.GetInput("action.jump") == "", "conflict_unbind");

            // Error recovery, unbind repeat, reset single & reset all
            BindingResult badAct = unb.State.Rebind("action.missing", "kb.e", ConflictPolicy.Swap);
            Assert(!badAct.Success && badAct.Error == BindingError.UnknownAction && object.ReferenceEquals(badAct.State, unb.State), "unknown_action");
            BindingResult uRepeat = badAct.State.Unbind("action.jump");
            Assert(uRepeat.Success && object.ReferenceEquals(uRepeat.State, badAct.State), "unbind_repeat");
            BindingResult rstConflict = uRepeat.State.ResetAction("action.move_forward", ConflictPolicy.Reject);
            Assert(!rstConflict.Success && rstConflict.Error == BindingError.DuplicateConflict, "reset_action_reject");
            BindingResult rstSwap = uRepeat.State.ResetAction("action.move_forward", ConflictPolicy.Swap);
            Assert(rstSwap.Success && rstSwap.State.GetInput("action.move_forward") == "kb.w" && rstSwap.State.GetInput("action.interact") == "mouse.left", "reset_action_swap");
            BindingResult rstAll = rstSwap.State.ResetAll();
            Assert(rstAll.Success && rstAll.State.GetAction("kb.w") == "action.move_forward" && rstAll.State.GetAction("kb.space") == "action.jump" && rstAll.State.GetAction("pad.south") == "action.interact", "reset_all");

            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
