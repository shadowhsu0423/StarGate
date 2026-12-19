using System;

namespace StarGate.Proposals.G044
{
    public static class DayLightTests
    {
        private static int _failed;
        private static void Check(bool cond, string name) { if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); } }
        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

        public static int Main()
        {
            DayLightConfig cfg, badCfg; string err; bool inside; DayLightSample s;
            Check(!DayLightConfig.TryCreate(0.0, 0.2, 0.3, 0.7, 0.8, 0.1, 1.0, out badCfg, out err), "cfg_zero_len");
            Check(!DayLightConfig.TryCreate(1200.0, 0.4, 0.3, 0.7, 0.8, 0.1, 1.0, out badCfg, out err), "cfg_order");
            Check(!DayLightConfig.TryCreate(1200.0, 0.2, 0.3, 0.7, 0.8, 1.2, 1.0, out badCfg, out err), "cfg_intensity");
            Check(DayLightConfig.TryCreate(1200.0, 0.2, 0.3, 0.7, 0.8, 0.1, 1.0, out cfg, out err), "cfg_valid");

            DayLightMachine m = new DayLightMachine(cfg);
            s = m.Sample();
            Check(s.DayIndex == 0 && s.Phase == DayPhase.Night && Near(s.Intensity, 0.1) && Near(s.SunElevation, -1.0), "init_night");
            Check(m.TryAdvance(300.0, out err), "adv_dawn");
            s = m.Sample();
            Check(s.Phase == DayPhase.Dawn && Near(s.Intensity, 0.55), "mid_dawn");
            Check(m.TryAdvance(300.0, out err), "adv_noon");
            s = m.Sample();
            Check(s.Phase == DayPhase.Day && Near(s.Intensity, 1.0) && Near(s.SunElevation, 1.0), "noon");
            Check(m.TryAdvance(300.0, out err), "adv_dusk");
            s = m.Sample();
            Check(s.Phase == DayPhase.Dusk && Near(s.Intensity, 0.55), "mid_dusk");
            Check(m.TryAdvance(300.0, out err) && m.DayIndex == 1 && Near(m.ElapsedSeconds, 0.0), "cross_midnight_exact");
            Check(m.TryAdvance(3000.0, out err) && m.DayIndex == 3 && Near(m.ElapsedSeconds, 600.0), "multi_day_jump");

            Check(DayLightMachine.TryIsInWindow(0.95, 0.85, 0.15, out inside) && inside, "win_cross_late");
            Check(DayLightMachine.TryIsInWindow(0.0, 0.85, 0.15, out inside) && inside, "win_cross_midnight");
            Check(DayLightMachine.TryIsInWindow(0.15, 0.85, 0.15, out inside) && !inside, "win_cross_end_excl");
            Check(DayLightMachine.TryIsInWindow(0.5, 0.2, 0.8, out inside) && inside, "win_normal");
            Check(!DayLightMachine.TryIsInWindow(1.0, 0.2, 0.8, out inside), "win_invalid_t");

            Check(m.TrySetTime(1000000L, 1190.0, out err) && m.TryAdvance(20.0, out err) && m.DayIndex == 1000001L && Near(m.ElapsedSeconds, 10.0), "no_day_cap");
            Check(m.TrySetTime(long.MaxValue, 1190.0, out err), "set_max_day");
            Check(!m.TryAdvance(20.0, out err) && err == "day_overflow" && m.DayIndex == long.MaxValue && Near(m.ElapsedSeconds, 1190.0), "overflow_atomic");
            Check(!m.TryAdvance(double.MaxValue, out err) && m.DayIndex == long.MaxValue && Near(m.ElapsedSeconds, 1190.0), "huge_delta_atomic");
            Check(!m.TryAdvance(-5.0, out err) && !m.TryAdvance(double.NaN, out err) && !m.TrySetTime(-1L, 0.0, out err) && m.DayIndex == long.MaxValue, "bad_inputs_atomic");
            Check(m.TryAdvance(5.0, out err) && m.DayIndex == long.MaxValue && Near(m.ElapsedSeconds, 1195.0), "recover_after_fail");

            Check(m.TrySetTime(10L, 0.0, out err), "reset_repeat");
            for (int i = 0; i < 3; i++) Check(m.TryAdvance(0.0, out err), "repeat_zero");
            Check(m.DayIndex == 10L && Near(m.ElapsedSeconds, 0.0), "repeat_zero_stable");
            for (int i = 0; i < 24; i++) Check(m.TryAdvance(50.0, out err), "repeat_step");
            Check(m.DayIndex == 11L && Near(m.ElapsedSeconds, 0.0), "repeat_step_midnight");
            Console.WriteLine(_failed == 0 ? "PASS: G044 DayLightTests" : "FAILURES: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
