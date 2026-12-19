namespace StarGate.Proposals.G020
{
    public enum PromptDevice { KeyboardMouse = 0, Gamepad = 1 }

    public struct PromptSwitchConfig
    {
        public float StickDeadzone;
        public float StickHoldSeconds;
        public float MouseMoveThreshold;
        public float SwitchCooldownSeconds;

        public static PromptSwitchConfig CreateDefault()
        {
            return new PromptSwitchConfig { StickDeadzone = 0.35f, StickHoldSeconds = 0.15f, MouseMoveThreshold = 4.0f, SwitchCooldownSeconds = 0.25f };
        }

        public bool IsValid()
        {
            return PromptSwitch.IsFinite(StickDeadzone) && StickDeadzone > 0f && StickDeadzone < 1f
                && PromptSwitch.IsFinite(StickHoldSeconds) && StickHoldSeconds >= 0f
                && PromptSwitch.IsFinite(MouseMoveThreshold) && MouseMoveThreshold > 0f
                && PromptSwitch.IsFinite(SwitchCooldownSeconds) && SwitchCooldownSeconds >= 0f;
        }
    }

    public struct InputSample
    {
        public float DeltaSeconds;
        public bool KeyOrMouseButton;
        public float MouseDeltaX, MouseDeltaY;
        public bool GamepadButton;
        public float StickX, StickY;
    }

    public struct PromptSwitchState
    {
        public PromptDevice ActiveDevice;
        public float CooldownRemaining;
        public float StickHoldElapsed;

        public static PromptSwitchState CreateInitial(PromptDevice initialDevice)
        {
            return new PromptSwitchState { ActiveDevice = initialDevice == PromptDevice.Gamepad ? PromptDevice.Gamepad : PromptDevice.KeyboardMouse };
        }
    }

    public static class PromptSwitch
    {
        internal static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }

        public static bool TryStep(PromptSwitchState current, InputSample sample, PromptSwitchConfig config, out PromptSwitchState next)
        {
            bool validDevice = current.ActiveDevice == PromptDevice.KeyboardMouse || current.ActiveDevice == PromptDevice.Gamepad;
            if (!config.IsValid() || !validDevice
                || !IsFinite(sample.DeltaSeconds) || sample.DeltaSeconds < 0f
                || !IsFinite(sample.MouseDeltaX) || !IsFinite(sample.MouseDeltaY)
                || !IsFinite(sample.StickX) || !IsFinite(sample.StickY)
                || !IsFinite(current.CooldownRemaining) || current.CooldownRemaining < 0f
                || !IsFinite(current.StickHoldElapsed) || current.StickHoldElapsed < 0f)
            {
                next = current;
                return false;
            }

            double cd = (double)current.CooldownRemaining - (double)sample.DeltaSeconds;
            float cooldown = cd > 0.0 ? (float)cd : 0f;
            bool hasKbm = sample.KeyOrMouseButton || Exceeds(sample.MouseDeltaX, sample.MouseDeltaY, config.MouseMoveThreshold);
            bool stickActive = Exceeds(sample.StickX, sample.StickY, config.StickDeadzone);
            PromptSwitchState res = new PromptSwitchState { ActiveDevice = current.ActiveDevice, CooldownRemaining = cooldown };

            if (current.ActiveDevice == PromptDevice.KeyboardMouse)
            {
                if (!hasKbm && sample.GamepadButton && cooldown == 0f)
                {
                    res.ActiveDevice = PromptDevice.Gamepad;
                    res.CooldownRemaining = config.SwitchCooldownSeconds;
                }
                else if (!hasKbm && !sample.GamepadButton && stickActive)
                {
                    double hold = (double)current.StickHoldElapsed + (double)sample.DeltaSeconds;
                    res.StickHoldElapsed = hold >= (double)config.StickHoldSeconds ? config.StickHoldSeconds : (float)hold;
                    if (cooldown == 0f && res.StickHoldElapsed >= config.StickHoldSeconds)
                    {
                        res.ActiveDevice = PromptDevice.Gamepad;
                        res.CooldownRemaining = config.SwitchCooldownSeconds;
                        res.StickHoldElapsed = 0f;
                    }
                }
            }
            else if (!sample.GamepadButton && hasKbm && cooldown == 0f)
            {
                res.ActiveDevice = PromptDevice.KeyboardMouse;
                res.CooldownRemaining = config.SwitchCooldownSeconds;
            }

            next = res;
            return true;
        }

        private static bool Exceeds(float x, float y, float threshold)
        {
            double dx = x, dy = y, t = threshold;
            return (dx * dx + dy * dy) > (t * t);
        }
    }
}
