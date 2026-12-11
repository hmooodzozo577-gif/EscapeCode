using TMPro;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Binds a TextMeshPro label to a localization key. Refreshes automatically when the language changes,
    /// shapes Arabic text, applies right-to-left ordering and mirrors the horizontal alignment.
    /// Use <see cref="SetKey"/> for formatted strings and <see cref="SetLiteral"/> for raw dynamic text.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("Localization key, e.g. menu.play")]
        public string key;
        [Tooltip("Swap Left/Right alignment when the interface is right-to-left.")]
        public bool mirrorAlignment = true;
        [Tooltip("Upper-case the English text (Arabic has no case).")]
        public bool upperCase;
        [Tooltip("Use the display font (Baloo Bhaijaan 2) in English; Arabic always uses the body font.")]
        public bool displayFont;

        TMP_Text label;
        HorizontalAlignmentOptions baseAlignment;
        object[] args;
        string literal;
        bool initialized;
        bool dirty;
        float lastWidth = -1f;

        public TMP_Text Label
        {
            get
            {
                Init();
                return label;
            }
        }

        void Init()
        {
            if (initialized) return;
            label = GetComponent<TMP_Text>();
            baseAlignment = label.horizontalAlignment;
            initialized = true;
        }

        void Awake() => Init();

        void OnEnable()
        {
            LocalizationManager.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => LocalizationManager.LanguageChanged -= Refresh;

        public void SetKey(string newKey, params object[] formatArgs)
        {
            key = newKey;
            args = formatArgs;
            literal = null;
            Refresh();
        }

        public void SetArgs(params object[] formatArgs)
        {
            args = formatArgs;
            Refresh();
        }

        public void SetLiteral(string text)
        {
            literal = text;
            Refresh();
        }

        public string CurrentLogicalText()
        {
            if (literal != null) return literal;
            if (string.IsNullOrEmpty(key)) return label != null ? label.text : "";
            string s = LocalizationManager.Format(key, args);
            if (upperCase && !LocalizationManager.IsRTL) s = s.ToUpperInvariant();
            return s;
        }

        public void Refresh()
        {
            Init();
            if (literal == null && string.IsNullOrEmpty(key)) return;
            bool rtl = LocalizationManager.IsRTL;
            string logical = CurrentLogicalText();
            bool arabic = ArabicShaper.ContainsArabic(logical);
            ApplyFont(rtl || arabic);
            ApplyFontFeatures(arabic);
            label.horizontalAlignment = rtl && mirrorAlignment ? Mirror(baseAlignment) : baseAlignment;
            lastWidth = label.rectTransform.rect.width;
            label.text = BidiFormatter.FormatForDisplay(label, logical);
            dirty = false;
        }

        System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag> latinFeatures;

        /// <summary>
        /// Arabic text is already shaped and reordered into visual order, so the font's OpenType kerning
        /// (designed for right-to-left logical order) must not be applied - it pushes pairs such as "خر" apart.
        /// Latin text keeps its normal kerning.
        /// </summary>
        void ApplyFontFeatures(bool arabic)
        {
            if (latinFeatures == null)
                latinFeatures = label.fontFeatures != null
                    ? new System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag>(label.fontFeatures)
                    : new System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag>();
            label.fontFeatures = arabic
                ? new System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag>()
                : new System.Collections.Generic.List<UnityEngine.TextCore.OTL_FeatureTag>(latinFeatures);
        }

        void ApplyFont(bool needsArabic)
        {
            if (!displayFont) return;
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            if (config == null || config.font == null) return;
            var wanted = !needsArabic && config.titleFont != null ? config.titleFont : config.font;
            if (label.font != wanted) label.font = wanted;
        }

        static HorizontalAlignmentOptions Mirror(HorizontalAlignmentOptions a)
        {
            switch (a)
            {
                case HorizontalAlignmentOptions.Left: return HorizontalAlignmentOptions.Right;
                case HorizontalAlignmentOptions.Right: return HorizontalAlignmentOptions.Left;
                case HorizontalAlignmentOptions.Justified: return HorizontalAlignmentOptions.Right;
                default: return a;
            }
        }

        // Arabic wrapping depends on the rect width: re-run the layout after the width changes.
        void OnRectTransformDimensionsChange()
        {
            if (!initialized || !isActiveAndEnabled) return;
            if (Mathf.Abs(label.rectTransform.rect.width - lastWidth) > 0.5f) dirty = true;
        }

        void LateUpdate()
        {
            if (dirty && LocalizationManager.IsRTL) Refresh();
            dirty = false;
        }
    }
}
