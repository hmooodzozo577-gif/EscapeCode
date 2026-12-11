using System.Collections.Generic;
using System.Text;

namespace EscapeCode
{
    /// <summary>
    /// Contextual Arabic shaping for TextMeshPro (which renders code points one by one and has no OpenType
    /// shaping). Each Arabic letter is replaced by its isolated / final / initial / medial presentation form
    /// (Unicode Arabic Presentation Forms-B) and lam + alef pairs become the mandatory ligatures.
    /// The output is still in logical order; <see cref="BidiFormatter"/> produces the visual order.
    /// Harakat (diacritics) are removed because TMP cannot position combining marks reliably.
    /// </summary>
    public static class ArabicShaper
    {
        struct Forms
        {
            public char Isolated, Final, Initial, Medial;
            public bool Dual; // joins on both sides; otherwise only joins to the previous (right) letter
        }

        static readonly Dictionary<char, Forms> Table = new Dictionary<char, Forms>();

        static ArabicShaper()
        {
            R('ء', 'ﺀ', 'ﺀ');                      // hamza (non-joining)
            R('آ', 'ﺁ', 'ﺂ');                      // alef madda
            R('أ', 'ﺃ', 'ﺄ');                      // alef hamza above
            R('ؤ', 'ﺅ', 'ﺆ');                      // waw hamza
            R('إ', 'ﺇ', 'ﺈ');                      // alef hamza below
            D('ئ', 'ﺉ', 'ﺊ', 'ﺋ', 'ﺌ');  // yeh hamza
            R('ا', 'ﺍ', 'ﺎ');                      // alef
            D('ب', 'ﺏ', 'ﺐ', 'ﺑ', 'ﺒ');  // beh
            R('ة', 'ﺓ', 'ﺔ');                      // teh marbuta
            D('ت', 'ﺕ', 'ﺖ', 'ﺗ', 'ﺘ');  // teh
            D('ث', 'ﺙ', 'ﺚ', 'ﺛ', 'ﺜ');  // theh
            D('ج', 'ﺝ', 'ﺞ', 'ﺟ', 'ﺠ');  // jeem
            D('ح', 'ﺡ', 'ﺢ', 'ﺣ', 'ﺤ');  // hah
            D('خ', 'ﺥ', 'ﺦ', 'ﺧ', 'ﺨ');  // khah
            R('د', 'ﺩ', 'ﺪ');                      // dal
            R('ذ', 'ﺫ', 'ﺬ');                      // thal
            R('ر', 'ﺭ', 'ﺮ');                      // reh
            R('ز', 'ﺯ', 'ﺰ');                      // zain
            D('س', 'ﺱ', 'ﺲ', 'ﺳ', 'ﺴ');  // seen
            D('ش', 'ﺵ', 'ﺶ', 'ﺷ', 'ﺸ');  // sheen
            D('ص', 'ﺹ', 'ﺺ', 'ﺻ', 'ﺼ');  // sad
            D('ض', 'ﺽ', 'ﺾ', 'ﺿ', 'ﻀ');  // dad
            D('ط', 'ﻁ', 'ﻂ', 'ﻃ', 'ﻄ');  // tah
            D('ظ', 'ﻅ', 'ﻆ', 'ﻇ', 'ﻈ');  // zah
            D('ع', 'ﻉ', 'ﻊ', 'ﻋ', 'ﻌ');  // ain
            D('غ', 'ﻍ', 'ﻎ', 'ﻏ', 'ﻐ');  // ghain
            D('ف', 'ﻑ', 'ﻒ', 'ﻓ', 'ﻔ');  // feh
            D('ق', 'ﻕ', 'ﻖ', 'ﻗ', 'ﻘ');  // qaf
            D('ك', 'ﻙ', 'ﻚ', 'ﻛ', 'ﻜ');  // kaf
            D('ل', 'ﻝ', 'ﻞ', 'ﻟ', 'ﻠ');  // lam
            D('م', 'ﻡ', 'ﻢ', 'ﻣ', 'ﻤ');  // meem
            D('ن', 'ﻥ', 'ﻦ', 'ﻧ', 'ﻨ');  // noon
            D('ه', 'ﻩ', 'ﻪ', 'ﻫ', 'ﻬ');  // heh
            R('و', 'ﻭ', 'ﻮ');                      // waw
            R('ى', 'ﻯ', 'ﻰ');                      // alef maksura
            D('ي', 'ﻱ', 'ﻲ', 'ﻳ', 'ﻴ');  // yeh
        }

        static void R(char c, char iso, char fin) =>
            Table[c] = new Forms { Isolated = iso, Final = fin, Initial = iso, Medial = fin, Dual = false };

        static void D(char c, char iso, char fin, char ini, char med) =>
            Table[c] = new Forms { Isolated = iso, Final = fin, Initial = ini, Medial = med, Dual = true };

        const char Lam = 'ل';
        const char Tatweel = 'ـ';
        const char Hamza = 'ء';

        public static bool IsArabicChar(char c) =>
            (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (IsArabicChar(c)) return true;
            return false;
        }

        static bool IsHaraka(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';

        /// <summary>Letter can connect to the following (left) letter.</summary>
        static bool JoinsForward(char c) => c == Tatweel || (Table.TryGetValue(c, out var f) && f.Dual);

        /// <summary>Letter can connect to the preceding (right) letter.</summary>
        static bool JoinsBackward(char c) => c == Tatweel || (Table.ContainsKey(c) && c != Hamza);

        static bool LamAlef(char alef, out char isolated, out char final)
        {
            switch (alef)
            {
                case 'آ': isolated = 'ﻵ'; final = 'ﻶ'; return true;
                case 'أ': isolated = 'ﻷ'; final = 'ﻸ'; return true;
                case 'إ': isolated = 'ﻹ'; final = 'ﻺ'; return true;
                case 'ا': isolated = 'ﻻ'; final = 'ﻼ'; return true;
                default: isolated = final = '\0'; return false;
            }
        }

        public static string Shape(string input)
        {
            if (!ContainsArabic(input)) return input;
            var letters = new List<char>(input.Length);
            foreach (char c in input)
                if (!IsHaraka(c)) letters.Add(c);

            var sb = new StringBuilder(letters.Count);
            for (int i = 0; i < letters.Count; i++)
            {
                char c = letters[i];
                char prev = i > 0 ? letters[i - 1] : '\0';
                char next = i + 1 < letters.Count ? letters[i + 1] : '\0';
                bool joinPrev = prev != '\0' && JoinsForward(prev) && JoinsBackward(c);

                if (c == Lam && LamAlef(next, out char iso, out char fin))
                {
                    sb.Append(joinPrev ? fin : iso);
                    i++;
                    continue;
                }
                if (!Table.TryGetValue(c, out var forms))
                {
                    sb.Append(c);
                    continue;
                }
                bool joinNext = forms.Dual && next != '\0' && JoinsBackward(next);
                if (joinPrev && joinNext) sb.Append(forms.Medial);
                else if (joinPrev) sb.Append(forms.Final);
                else if (joinNext) sb.Append(forms.Initial);
                else sb.Append(forms.Isolated);
            }
            return sb.ToString();
        }
    }
}
