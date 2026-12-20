using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
#endif
public sealed class PadInput
{
    public bool Connected { get; private set; }
    public Vector2 Move { get; private set; }
    public Vector2 Look { get; private set; }
    public bool Level { get; private set; }
    public bool Sprint { get; private set; }
    public bool Smaller { get; private set; }
    public bool Larger { get; private set; }
    public bool Undo { get; private set; }
    public bool Build { get; private set; }
    public bool Interact { get; private set; }
    public bool Confirm { get; private set; }
    public bool Jump { get; private set; }
    public bool ChangeView { get; private set; }
    public bool Dig { get; private set; }
    public bool Place { get; private set; }
    public bool ReturnHome { get; private set; }
    public bool Pause { get; private set; }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const float Deadzone = 0.24f;
    private const byte TriggerThreshold = 30;
    private bool _disabled;
    private int _activeIndex = -1;
    private int _prevMask;
    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short ThumbLX;
        public short ThumbLY;
        public short ThumbRX;
        public short ThumbRY;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern uint XInputGetState(uint userIndex, out XInputState state);
#endif

    public void Poll()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (_disabled) { Clear(); return; }
        for (uint i = 0; i < 4; i++)
        {
            XInputState state;
            try
            {
                if (XInputGetState(i, out state) != 0) continue;
            }
            catch (DllNotFoundException)
            {
                _disabled = true;
                Clear();
                return;
            }
            catch (EntryPointNotFoundException)
            {
                _disabled = true;
                Clear();
                return;
            }
            XInputGamepad g = state.Gamepad;
            int mask = BuildMask(g);
            int pressed = (!Connected || _activeIndex != (int)i) ? 0 : (mask & ~_prevMask);
            Connected = true;
            _activeIndex = (int)i;
            _prevMask = mask;
            Move = ApplyStick(g.ThumbLX, g.ThumbLY);
            Look = ApplyStick(g.ThumbRX, g.ThumbRY);
            Level = (pressed & 128) != 0;
            Sprint = (mask & 256) != 0;
            Smaller = (pressed & 256) != 0;
            Larger = (pressed & 512) != 0;
            Undo = (pressed & 1024) != 0;
            Build = (pressed & 64) != 0;
            Interact = (pressed & 2048) != 0;
            Confirm = (pressed & 1) != 0;
            Jump = (mask & 1) != 0;
            ChangeView = (pressed & 2) != 0;
            Dig = (mask & 4) != 0;
            Place = (mask & 8) != 0;
            ReturnHome = (pressed & 16) != 0;
            Pause = (pressed & 32) != 0;
            return;
        }
#endif
        Clear();
    }

    private void Clear()
    {
        Connected = false;
        Move = Look = Vector2.zero;
        Interact = Confirm = Sprint = Level = Smaller = Larger = Undo = Build = Jump = ChangeView = Dig = Place = ReturnHome = Pause = false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        _activeIndex = -1;
        _prevMask = 0;
#endif
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static int BuildMask(XInputGamepad g)
    {
        int m = 0;
        if ((g.Buttons & 0x1000) != 0) m |= 1;
        if ((g.Buttons & 0x8000) != 0) m |= 2;
        if (g.RightTrigger > TriggerThreshold) m |= 4;
        if (g.LeftTrigger > TriggerThreshold) m |= 8;
        if ((g.Buttons & 0x0020) != 0) m |= 16;
        if ((g.Buttons & 0x0010) != 0) m |= 32;
        if ((g.Buttons & 0x4000) != 0) m |= 64;
        if ((g.Buttons & 0x2000) != 0) m |= 128;
        if ((g.Buttons & 0x0100) != 0) m |= 256;
        if ((g.Buttons & 0x0200) != 0) m |= 512;
        if ((g.Buttons & 0x0004) != 0) m |= 1024;
        if ((g.Buttons & 0x0008) != 0) m |= 2048;
        return m;
    }

    private static Vector2 ApplyStick(short x, short y)
    {
        Vector2 v = new Vector2(Mathf.Clamp(x / 32767f, -1f, 1f), Mathf.Clamp(y / 32767f, -1f, 1f));
        float mag = v.magnitude;
        if (mag <= Deadzone) return Vector2.zero;
        return (v / mag) * Mathf.Clamp01((mag - Deadzone) / (1f - Deadzone));
    }
#endif
}
