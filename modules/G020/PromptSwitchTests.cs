using System;

namespace StarGate.Proposals.G020
{
    public static class PromptSwitchTests
    {
        private static int failed;

        private static void Check(bool cond, string name)
        {
            if (!cond) { Console.WriteLine("FAIL: " + name); failed++; }
        }

        private static void Step(ref PromptSwitchState state, InputSample sample, PromptSwitchConfig cfg, string name)
        {
            PromptSwitchState next;
            Check(PromptSwitch.TryStep(state, sample, cfg, out next), name);
            state = next;
        }

        public static int Main()
        {
            PromptSwitchConfig cfg = PromptSwitchConfig.CreateDefault();
            PromptSwitchState s = PromptSwitchState.CreateInitial(PromptDevice.KeyboardMouse);
            PromptSwitchState n;

            // 1. 搖桿漂移、死區邊界、短暫脈衝與鍵鼠優先
            for (int i = 0; i < 50; i++) Step(ref s, new InputSample { DeltaSeconds = 0.05f, StickX = 0.35f }, cfg, "drift");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse && s.StickHoldElapsed == 0f, "drift-no-steal");
            Step(ref s, new InputSample { DeltaSeconds = 0.10f, StickX = 0.8f }, cfg, "spike");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse && s.StickHoldElapsed > 0f, "spike-hold");
            Step(ref s, new InputSample { DeltaSeconds = 0.05f, KeyOrMouseButton = true, StickX = 0.9f }, cfg, "kbm-tie");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse && s.StickHoldElapsed == 0f, "kbm-priority");

            // 2. 正常切換、冷卻與滑鼠門檻邊界
            Step(ref s, new InputSample { DeltaSeconds = 0.08f, StickX = 0.8f }, cfg, "hold-1");
            Step(ref s, new InputSample { DeltaSeconds = 0.08f, StickX = 0.8f }, cfg, "hold-2");
            Check(s.ActiveDevice == PromptDevice.Gamepad && s.CooldownRemaining == cfg.SwitchCooldownSeconds, "to-pad");
            Step(ref s, new InputSample { DeltaSeconds = 0.10f, MouseDeltaX = 10f }, cfg, "cd-block");
            Check(s.ActiveDevice == PromptDevice.Gamepad, "stay-pad-in-cd");
            Step(ref s, new InputSample { DeltaSeconds = 0.20f, MouseDeltaX = 4.0f }, cfg, "mouse-eq");
            Check(s.ActiveDevice == PromptDevice.Gamepad, "mouse-eq-no-switch");
            Step(ref s, new InputSample { DeltaSeconds = 0.05f, MouseDeltaX = 4.1f }, cfg, "mouse-gt");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse, "to-kbm");

            // 3. 錯誤輸入不部分寫入與後續恢復
            PromptSwitchState beforeErr = s;
            Check(!PromptSwitch.TryStep(s, new InputSample { DeltaSeconds = -0.1f, GamepadButton = true }, cfg, out n) && n.Equals(beforeErr), "neg-dt");
            Check(!PromptSwitch.TryStep(s, new InputSample { DeltaSeconds = 0.1f, StickX = float.NaN }, cfg, out n) && n.Equals(beforeErr), "nan");
            PromptSwitchConfig badCfg = cfg;
            badCfg.StickDeadzone = 1.0f;
            Check(!PromptSwitch.TryStep(s, new InputSample { DeltaSeconds = 0.1f, GamepadButton = true }, badCfg, out n) && n.Equals(beforeErr), "bad-cfg");
            Step(ref s, new InputSample { DeltaSeconds = 0.30f, GamepadButton = true }, cfg, "recover");
            Check(s.ActiveDevice == PromptDevice.Gamepad, "recovered-to-pad");

            // 4. 極端值防溢位與重複輸入穩定性
            Step(ref s, new InputSample { DeltaSeconds = float.MaxValue, MouseDeltaX = float.MaxValue }, cfg, "max-float");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse && !float.IsNaN(s.CooldownRemaining), "max-safe");
            for (int i = 0; i < 200; i++) Step(ref s, new InputSample { DeltaSeconds = 10f, KeyOrMouseButton = true }, cfg, "repeat");
            Check(s.ActiveDevice == PromptDevice.KeyboardMouse && s.CooldownRemaining == 0f, "repeat-stable");
            Console.WriteLine(failed == 0 ? "ALL PASSED" : "FAILED: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
