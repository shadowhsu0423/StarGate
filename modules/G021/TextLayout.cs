using System;
using System.Collections.Generic;
using System.Text;

namespace StarGate.Proposals.G021
{
    public struct LayoutOptions
    {
        public int MaxUnits, HalfWidthUnits, FullWidthUnits, MaxUnitSuffixChars;

        public static LayoutOptions CreateDefault(int maxUnits)
        {
            LayoutOptions o = new LayoutOptions();
            o.MaxUnits = maxUnits; o.HalfWidthUnits = 1;
            o.FullWidthUnits = 2; o.MaxUnitSuffixChars = 6;
            return o;
        }
    }

    public static class TextLayout
    {
        public static bool IsFullWidth(char c)
        {
            return (c >= '\u3000' && c <= '\u30FF') || (c >= '\u3400' && c <= '\u4DBF')
                || (c >= '\u4E00' && c <= '\u9FFF') || (c >= '\uAC00' && c <= '\uD7AF')
                || (c >= '\uF900' && c <= '\uFAFF') || (c >= '\uFF01' && c <= '\uFF60')
                || (c >= '\uFFE0' && c <= '\uFFE6');
        }

        public static bool TryWrap(string text, LayoutOptions options, IList<string> output, out string error)
        {
            error = null;
            if (text == null || output == null) { error = "err.null_arg"; return false; }
            if (options.MaxUnits <= 0 || options.HalfWidthUnits <= 0 || options.FullWidthUnits <= 0
                || options.MaxUnitSuffixChars < 0 || options.HalfWidthUnits > options.MaxUnits)
            { error = "err.invalid_options"; return false; }
            List<string> staged = new List<string>();
            StringBuilder line = new StringBuilder();
            long lineW = 0;
            for (int i = 0; i < text.Length; )
            {
                char c = text[i];
                if (c == '\r' || c == '\n')
                {
                    staged.Add(line.ToString()); line.Length = 0; lineW = 0;
                    i += (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') ? 2 : 1;
                    continue;
                }
                int end = NextTokenEnd(text, i, options.MaxUnitSuffixChars);
                bool isSpace = (end == i + 1 && (c == ' ' || c == '\t'));
                if (isSpace && line.Length == 0) { i = end; continue; }
                long tokW = Measure(text, i, end, options);
                if (tokW <= (long)options.MaxUnits - lineW) { line.Append(text, i, end - i); lineW += tokW; }
                else if (isSpace) FlushTrimmed(staged, line, ref lineW);
                else if (tokW <= options.MaxUnits)
                {
                    if (line.Length > 0) FlushTrimmed(staged, line, ref lineW);
                    line.Append(text, i, end - i);
                    lineW = tokW;
                }
                else
                {
                    if (line.Length > 0) FlushTrimmed(staged, line, ref lineW);
                    for (int k = i; k < end; k++)
                    {
                        int cw = IsFullWidth(text[k]) ? options.FullWidthUnits : options.HalfWidthUnits;
                        if (cw > options.MaxUnits) { error = "err.char_too_wide"; return false; }
                        if (cw > (long)options.MaxUnits - lineW) FlushTrimmed(staged, line, ref lineW);
                        line.Append(text[k]);
                        lineW += cw;
                    }
                }
                i = end;
            }
            staged.Add(line.ToString());
            for (int s = 0; s < staged.Count; s++) output.Add(staged[s]);
            return true;
        }

        private static void FlushTrimmed(List<string> staged, StringBuilder line, ref long lineW)
        {
            while (line.Length > 0 && (line[line.Length - 1] == ' ' || line[line.Length - 1] == '\t')) line.Length--;
            staged.Add(line.ToString()); line.Length = 0; lineW = 0;
        }

        private static long Measure(string text, int start, int end, LayoutOptions o)
        {
            long sum = 0;
            for (int i = start; i < end; i++) sum += IsFullWidth(text[i]) ? o.FullWidthUnits : o.HalfWidthUnits;
            return sum;
        }

        private static int NextTokenEnd(string text, int i, int maxSuffix)
        {
            char c = text[i];
            if (c == ' ' || c == '\t') return i + 1;
            bool signedNum = (c == '+' || c == '-') && i + 1 < text.Length && IsDigit(text[i + 1]);
            if (IsDigit(c) || signedNum)
            {
                int j = signedNum ? i + 2 : i + 1;
                while (j < text.Length && (IsDigit(text[j]) || ((text[j] == '.' || text[j] == ',') && j + 1 < text.Length && IsDigit(text[j + 1])))) j++;
                int u = 0;
                while (j < text.Length && u < maxSuffix && IsUnitChar(text[j])) { j++; u++; }
                return j;
            }
            if (IsAsciiLetter(c))
            {
                int j = i + 1;
                while (j < text.Length && (IsAsciiLetter(text[j]) || text[j] == '-' || text[j] == '\'')) j++;
                return j;
            }
            return i + 1;
        }

        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }
        private static bool IsAsciiLetter(char c) { return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'); }
        private static bool IsUnitChar(char c)
        {
            return IsAsciiLetter(c) || c == '%' || c == '/' || c == '\u00B0' || c == '\u2103' || c == '\u2109' || c == '\uFF05' || c == '\u00B2' || c == '\u00B3';
        }
    }
}
