using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Mirrors a UI element for right-to-left languages: flips its horizontal anchors / pivot / position
    /// (e.g. the HUD panel moves from the top-left to the top-right) and reverses horizontal layout groups.
    /// </summary>
    [DisallowMultipleComponent]
    public class RtlMirror : MonoBehaviour
    {
        public bool mirrorPosition = true;
        public bool reverseHorizontalLayout = true;

        RectTransform rect;
        Vector2 anchorMin, anchorMax, pivot, anchoredPosition;
        HorizontalOrVerticalLayoutGroup layout;
        bool baseReverse;
        TextAnchor baseAnchor;
        bool captured;
        bool appliedRtl;

        void Capture()
        {
            if (captured) return;
            rect = transform as RectTransform;
            if (rect != null)
            {
                anchorMin = rect.anchorMin;
                anchorMax = rect.anchorMax;
                pivot = rect.pivot;
                anchoredPosition = rect.anchoredPosition;
            }
            layout = GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (layout != null)
            {
                baseReverse = layout.reverseArrangement;
                baseAnchor = layout.childAlignment;
            }
            captured = true;
        }

        void Awake() => Capture();

        void OnEnable()
        {
            LocalizationManager.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => LocalizationManager.LanguageChanged -= Apply;

        public void Apply()
        {
            Capture();
            bool rtl = LocalizationManager.IsRTL;
            if (rect != null && mirrorPosition)
            {
                if (rtl)
                {
                    rect.anchorMin = new Vector2(1f - anchorMax.x, anchorMin.y);
                    rect.anchorMax = new Vector2(1f - anchorMin.x, anchorMax.y);
                    rect.pivot = new Vector2(1f - pivot.x, pivot.y);
                    rect.anchoredPosition = new Vector2(-anchoredPosition.x, anchoredPosition.y);
                }
                else if (appliedRtl)
                {
                    rect.anchorMin = anchorMin;
                    rect.anchorMax = anchorMax;
                    rect.pivot = pivot;
                    rect.anchoredPosition = anchoredPosition;
                }
            }
            if (layout != null && reverseHorizontalLayout)
            {
                // Horizontal groups reverse their child order; every group mirrors its child alignment.
                if (layout is HorizontalLayoutGroup)
                    layout.reverseArrangement = rtl ? !baseReverse : baseReverse;
                layout.childAlignment = rtl ? MirrorAnchor(baseAnchor) : baseAnchor;
                LayoutRebuilder.MarkLayoutForRebuild(rect);
            }
            appliedRtl = rtl;
        }

        static TextAnchor MirrorAnchor(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }
    }
}
