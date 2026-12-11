using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Simplified Unicode bidirectional algorithm for right-to-left paragraphs (enough for UI text):
    /// Arabic runs are reversed, Latin words and numbers keep their left-to-right order, neutral characters
    /// (spaces / punctuation) take the direction of their surroundings, and brackets are mirrored.
    /// Also performs line wrapping in logical order so multi-line Arabic text reads top-to-bottom correctly.
    /// </summary>
    public static class BidiFormatter
    {
        enum CharType { R, L, EN, Separator, Neutral }

        static CharType Classify(char c)
        {
            if (ArabicShaper.IsArabicChar(c))
            {
                if (c >= '٠' && c <= '٩') return CharType.EN;
                return CharType.R;
            }
            if (char.IsDigit(c)) return CharType.EN;
            if (char.IsLetter(c)) return CharType.L;
            if (c == '/' || c == ':' || c == '.' || c == ',' || c == '%' || c == '+' || c == '-') return CharType.Separator;
            return CharType.Neutral;
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }

        /// <summary>Converts one logical RTL line into visual (left-to-right display) order.</summary>
        public static string ToVisual(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            int n = line.Length;
            var types = new CharType[n];
            for (int i = 0; i < n; i++) types[i] = Classify(line[i]);

            // Separators between two numbers belong to the number (e.g. 0/1, 12:30, 3.5).
            for (int i = 0; i < n; i++)
            {
                if (types[i] != CharType.Separator) continue;
                bool numberBefore = i > 0 && types[i - 1] == CharType.EN;
                bool numberAfter = i + 1 < n && types[i + 1] == CharType.EN;
                types[i] = numberBefore && numberAfter ? CharType.EN : CharType.Neutral;
            }

            // Embedding levels: 1 = RTL, 2 = LTR inside the RTL paragraph.
            var levels = new int[n];
            for (int i = 0; i < n; i++)
                levels[i] = types[i] == CharType.R ? 1 : types[i] == CharType.Neutral ? -1 : 2;

            // Neutrals: LTR only when surrounded by Latin letters on both sides (numbers count as RTL here).
            for (int i = 0; i < n; i++)
            {
                if (levels[i] != -1) continue;
                int j = i;
                while (j < n && levels[j] == -1) j++;
                CharType before = i > 0 ? types[i - 1] : CharType.R;
                CharType after = j < n ? types[j] : CharType.R;
                int level = before == CharType.L && after == CharType.L ? 2 : 1;
                for (int k = i; k < j; k++) levels[k] = level;
                i = j - 1;
            }

            // Reorder: reverse the whole line, then restore each LTR run.
            var chars = line.ToCharArray();
            System.Array.Reverse(chars);
            System.Array.Reverse(levels);
            for (int i = 0; i < n; i++)
            {
                if (levels[i] == 1) chars[i] = Mirror(chars[i]);
            }
            for (int i = 0; i < n; i++)
            {
                if (levels[i] != 2) continue;
                int j = i;
                while (j < n && levels[j] == 2) j++;
                System.Array.Reverse(chars, i, j - i);
                i = j - 1;
            }
            return new string(chars);
        }

        /// <summary>
        /// Full pipeline for a TMP text: shape Arabic, wrap in logical order using the text's own metrics,
        /// convert each line to visual order. Non-Arabic strings are returned unchanged.
        /// </summary>
        public static string FormatForDisplay(TMP_Text text, string logical)
        {
            if (!ArabicShaper.ContainsArabic(logical)) return logical;
            string shaped = ArabicShaper.Shape(logical);
            float width = 0f;
            bool wrap = false;
            if (text != null)
            {
                wrap = text.textWrappingMode != TextWrappingModes.NoWrap && text.textWrappingMode != TextWrappingModes.PreserveWhitespaceNoWrap;
                var margin = text.margin;
                width = text.rectTransform.rect.width - margin.x - margin.z;
            }
            var sb = new StringBuilder(shaped.Length + 8);
            var paragraphs = shaped.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0) sb.Append('\n');
                var lines = wrap && width > 4f ? Wrap(text, paragraphs[p], width * 0.97f) : new List<string> { paragraphs[p] };
                for (int l = 0; l < lines.Count; l++)
                {
                    if (l > 0) sb.Append('\n');
                    sb.Append(ToVisual(lines[l]));
                }
            }
            return sb.ToString();
        }

        static List<string> Wrap(TMP_Text text, string paragraph, float width)
        {
            var lines = new List<string>();
            var words = paragraph.Split(' ');
            var current = new StringBuilder();
            foreach (var word in words)
            {
                if (current.Length == 0)
                {
                    current.Append(word);
                    continue;
                }
                string candidate = current + " " + word;
                if (Measure(text, candidate) <= width)
                {
                    current.Append(' ').Append(word);
                }
                else
                {
                    lines.Add(current.ToString());
                    current.Clear().Append(word);
                }
            }
            lines.Add(current.ToString());
            return lines;
        }

        static float Measure(TMP_Text text, string logicalLine)
        {
            Vector2 size = text.GetPreferredValues(ToVisual(logicalLine), Mathf.Infinity, Mathf.Infinity);
            return size.x;
        }
    }
}
