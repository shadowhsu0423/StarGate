using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G021
{
    public static class TextLayoutTests
    {
        private static int _failed;

        private static void Check(string name, bool cond)
        {
            if (!cond) { _failed++; Console.WriteLine("FAIL: " + name); }
        }

        private static bool Eq(IList<string> actual, params string[] expected)
        {
            if (actual.Count != expected.Length) return false;
            for (int i = 0; i < expected.Length; i++) if (actual[i] != expected[i]) return false;
            return true;
        }

        public static int Main()
        {
            string err;
            List<string> r = new List<string>();
            Check("cjk_unit", TextLayout.TryWrap("負重120kg以上", LayoutOptions.CreateDefault(8), r, out err) && err == null && Eq(r, "負重", "120kg以", "上"));
            r.Clear();
            Check("en_signed_unit", TextLayout.TryWrap("Power +3.5m/s!", LayoutOptions.CreateDefault(8), r, out err) && Eq(r, "Power", "+3.5m/s!"));
            r.Clear();
            Check("cjk_nospace", TextLayout.TryWrap("超長無空格斷行測試", LayoutOptions.CreateDefault(6), r, out err) && Eq(r, "超長無", "空格斷", "行測試"));
            r.Clear();
            Check("hard_split_nl", TextLayout.TryWrap("ABCDEF\r\n\nG", LayoutOptions.CreateDefault(4), r, out err) && Eq(r, "ABCD", "EF", "", "G"));
            r.Clear();
            Check("empty", TextLayout.TryWrap("", LayoutOptions.CreateDefault(4), r, out err) && Eq(r, ""));
            r.Clear();
            LayoutOptions maxOpt = LayoutOptions.CreateDefault(int.MaxValue);
            maxOpt.HalfWidthUnits = int.MaxValue;
            maxOpt.FullWidthUnits = int.MaxValue;
            Check("no_overflow", TextLayout.TryWrap("AB", maxOpt, r, out err) && Eq(r, "A", "B"));
            r.Clear();
            r.Add("keep");
            Check("no_partial_write", !TextLayout.TryWrap("A中", LayoutOptions.CreateDefault(1), r, out err) && err == "err.char_too_wide" && Eq(r, "keep"));
            Check("invalid_args", !TextLayout.TryWrap(null, LayoutOptions.CreateDefault(4), r, out err) && err == "err.null_arg" && Eq(r, "keep"));
            Check("invalid_opt", !TextLayout.TryWrap("A", LayoutOptions.CreateDefault(0), r, out err) && err == "err.invalid_options" && Eq(r, "keep"));
            Check("recover", TextLayout.TryWrap("A中", LayoutOptions.CreateDefault(4), r, out err) && err == null && Eq(r, "keep", "A中"));
            List<string> a = new List<string>(), b = new List<string>();
            Check("repeat", TextLayout.TryWrap("重120kg", LayoutOptions.CreateDefault(6), a, out err) && TextLayout.TryWrap("重120kg", LayoutOptions.CreateDefault(6), b, out err) && Eq(a, "重", "120kg") && Eq(b, "重", "120kg"));
            Console.WriteLine(_failed == 0 ? "PASS" : "FAIL_COUNT=" + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
