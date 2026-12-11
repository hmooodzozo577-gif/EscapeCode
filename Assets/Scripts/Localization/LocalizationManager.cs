using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace EscapeCode
{
    public enum Language
    {
        English,
        Arabic
    }

    /// <summary>
    /// Key-based localization backed by a UTF-8 TSV table (Assets/Localization/strings.tsv: key, en, ar).
    /// Switching language raises <see cref="LanguageChanged"/> so every <see cref="LocalizedText"/>
    /// refreshes immediately without reloading scenes.
    /// </summary>
    public static class LocalizationManager
    {
        static readonly Dictionary<string, string> English = new Dictionary<string, string>();
        static readonly Dictionary<string, string> Arabic = new Dictionary<string, string>();
        static readonly HashSet<string> ReportedMissing = new HashSet<string>();

        public static Language Current { get; private set; } = Language.English;
        public static bool IsRTL => Current == Language.Arabic;
        public static bool IsLoaded { get; private set; }
        public static event Action LanguageChanged;

        public static IEnumerable<string> Keys => English.Keys;

        public static void Initialize(TextAsset table, string savedLanguageCode)
        {
            if (table != null) LoadTable(table.text);
            Current = string.IsNullOrEmpty(savedLanguageCode) ? DetectSystemLanguage() : FromCode(savedLanguageCode);
        }

        public static void LoadTable(string tsv)
        {
            English.Clear();
            Arabic.Clear();
            ReportedMissing.Clear();
            var lines = tsv.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (i == 0 || line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split('\t');
                if (cols.Length < 3) continue;
                string key = cols[0].Trim();
                if (key.Length == 0) continue;
                English[key] = Unescape(cols[1]);
                Arabic[key] = Unescape(cols[2]);
            }
            IsLoaded = English.Count > 0;
        }

        static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t").Trim();

        public static Language DetectSystemLanguage() =>
            Application.systemLanguage == SystemLanguage.Arabic ? Language.Arabic : Language.English;

        public static string ToCode(Language l) => l == Language.Arabic ? "ar" : "en";
        public static Language FromCode(string code) => code == "ar" ? Language.Arabic : Language.English;

        public static void SetLanguage(Language language, bool persist = true)
        {
            bool changed = language != Current;
            Current = language;
            if (persist)
            {
                SaveManager.Data.language = ToCode(language);
                SaveManager.Save();
            }
            if (changed) LanguageChanged?.Invoke();
        }

        public static bool HasKey(string key) => English.ContainsKey(key);

        public static string Get(string key) => Get(key, Current);

        public static string Get(string key, Language language)
        {
            if (string.IsNullOrEmpty(key)) return "";
            var table = language == Language.Arabic ? Arabic : English;
            if (table.TryGetValue(key, out var value) && value.Length > 0) return value;
            if (English.TryGetValue(key, out var fallback) && fallback.Length > 0) return fallback;
            if (ReportedMissing.Add(key)) Debug.LogWarning($"[Localization] Missing key '{key}'");
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0) return pattern;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }
    }
}
