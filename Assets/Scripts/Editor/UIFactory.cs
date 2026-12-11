using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode.EditorTools
{
    public enum ButtonStyle
    {
        Primary,
        Secondary,
        Danger
    }

    /// <summary>Shared look of the generated interface: the design package UI kit (Assets/Art/UI) plus fonts.</summary>
    public class UIStyle
    {
        public TMP_FontAsset font;
        public TMP_FontAsset displayFont;
        public Sprite panel, dialog, notification;
        public readonly Dictionary<ButtonStyle, Sprite[]> buttons = new Dictionary<ButtonStyle, Sprite[]>(); // normal, hover, pressed, disabled
        public Sprite cardUnlocked, cardLocked, cardCompleted;
        public Sprite sliderTrack, sliderFill, sliderHandle, toggleOff, toggleOn, warningVignette;
        public Sprite keycap, divider, white, vignette;
        public readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        public Sprite Icon(string name) => icons.TryGetValue(name, out var s) ? s : null;
    }

    /// <summary>
    /// Editor-time builder for uGUI + TextMeshPro hierarchies. Everything it creates is ordinary serialized
    /// UI that can be edited in the Inspector after generation.
    /// </summary>
    public static class UIFactory
    {
        public static UIStyle Style;
        const int UILayer = 5;

        public static readonly Color DimColor = new Color(0.02f, 0.03f, 0.08f, 0.66f);

        public static GameObject Go(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform RT(Component c) => (RectTransform)c.transform;
        public static RectTransform RT(GameObject g) => (RectTransform)g.transform;

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Canvas Canvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = UILayer;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100;
            return canvas;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var go = Go(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            if (!sliced) img.preserveAspect = true;
            return img;
        }

        public static Image FullScreenImage(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var img = Image(parent, name, sprite, color);
            img.preserveAspect = false;
            img.raycastTarget = raycast;
            Stretch(RT(img));
            return img;
        }

        /// <summary>Localized TextMeshPro label. display = Baloo Bhaijaan 2 in English (titles, buttons, numbers).</summary>
        public static TextMeshProUGUI Text(Transform parent, string name, string key, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool wrap = false, bool upper = false, bool display = false)
        {
            var go = Go(name, parent);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = display && Style.displayFont != null ? Style.displayFont : Style.font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = false;
            t.text = key ?? "";
            if (!string.IsNullOrEmpty(key))
            {
                var loc = go.AddComponent<LocalizedText>();
                loc.key = key;
                loc.upperCase = upper;
                loc.displayFont = display;
                string preview = LocalizationManager.HasKey(key) ? LocalizationManager.Get(key, Language.English) : key;
                t.text = upper ? preview.ToUpperInvariant() : preview;
            }
            return t;
        }

        public static TextMeshProUGUI Literal(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool display = true)
        {
            var t = Text(parent, name, null, size, color, align, false, false, display);
            t.text = text;
            return t;
        }

        public static LayoutElement Layout(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            if (prefW >= 0) le.minWidth = prefW;
            if (prefH >= 0) le.minHeight = prefH;
            return le;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool expandWidth = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding;
            v.childAlignment = align;
            v.childControlWidth = expandWidth;
            v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, RectOffset padding, TextAnchor align)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        public static void Spacer(Transform parent, float height, float flexH = -1)
        {
            var go = Go("Spacer", parent);
            Layout(go.transform, -1, height, -1, flexH);
        }

        static void ApplyButtonVisuals(Selectable s, Image bg, ButtonStyle style)
        {
            var set = Style.buttons[style];
            bg.sprite = set[0];
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.raycastTarget = true;
            s.targetGraphic = bg;
            s.transition = Selectable.Transition.SpriteSwap;
            s.spriteState = new SpriteState
            {
                highlightedSprite = set[1],
                selectedSprite = set[1],
                pressedSprite = set[2],
                disabledSprite = set[3]
            };
        }

        /// <summary>Icon + label button (design kit) with hover/click feedback; content order follows the language.</summary>
        public static Button Button(Transform parent, string name, string key, string icon, Vector2 size,
            float fontSize = 32, TextAnchor content = TextAnchor.MiddleCenter, bool back = false,
            ButtonStyle style = ButtonStyle.Secondary)
        {
            var go = Go(name, parent);
            RT(go).sizeDelta = size;
            var bg = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            ApplyButtonVisuals(button, bg, style);
            HLayout(go, 16, new RectOffset(30, 30, 6, 10), content);
            Color ink = style == ButtonStyle.Primary ? new Color(0.04f, 0.08f, 0.14f) : GameColors.Text;
            if (!string.IsNullOrEmpty(icon) && Style.Icon(icon) != null)
            {
                var ic = Image(go.transform, "Icon", Style.Icon(icon), style == ButtonStyle.Primary ? ink : GameColors.Cyan);
                Layout(ic, 32, 32);
            }
            var align = content == TextAnchor.MiddleLeft ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            var label = Text(go.transform, "Label", key, fontSize, ink, align, false, false, true);
            Layout(label, -1, size.y - 16, content == TextAnchor.MiddleLeft ? 1 : -1);
            var fx = go.AddComponent<UIButtonFX>();
            fx.backSound = back;
            go.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(button, size.x, size.y);
            return button;
        }

        public static Button IconButton(Transform parent, string name, string icon, Vector2 size, ButtonStyle style = ButtonStyle.Secondary)
        {
            var go = Go(name, parent);
            RT(go).sizeDelta = size;
            var bg = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            ApplyButtonVisuals(button, bg, style);
            var ic = Image(go.transform, "Icon", Style.Icon(icon), GameColors.Cyan);
            Stretch(RT(ic), size.x * 0.27f, size.x * 0.27f, size.y * 0.25f, size.y * 0.29f);
            ic.preserveAspect = true;
            go.AddComponent<UIButtonFX>().selectedScale = 1.08f;
            Layout(button, size.x, size.y);
            return button;
        }

        public static Slider Slider(Transform parent, string name, float width)
        {
            var go = Go(name, parent);
            RT(go).sizeDelta = new Vector2(width, 48);
            var slider = go.AddComponent<Slider>();
            var bg = Image(go.transform, "Background", Style.sliderTrack, Color.white, true);
            Stretch(RT(bg), 0, 0, 12, 12);
            var fillArea = Go("Fill Area", go.transform);
            Stretch(RT(fillArea), 0, 0, 12, 12);
            var fill = Image(fillArea.transform, "Fill", Style.sliderFill, Color.white, true);
            RT(fill).sizeDelta = Vector2.zero;
            var handleArea = Go("Handle Slide Area", go.transform);
            Stretch(RT(handleArea), 18, 18, 0, 0);
            var handle = Image(handleArea.transform, "Handle", Style.sliderHandle, Color.white);
            handle.raycastTarget = true;
            RT(handle).sizeDelta = new Vector2(36, 48);
            slider.fillRect = RT(fill);
            slider.handleRect = RT(handle);
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            var colors = slider.colors;
            colors.highlightedColor = new Color(0.75f, 1f, 1f);
            colors.selectedColor = new Color(0.75f, 1f, 1f);
            colors.pressedColor = new Color(0.5f, 0.9f, 1f);
            slider.colors = colors;
            go.AddComponent<UIButtonFX>().clickSound = false;
            Layout(slider, width, 48);
            return slider;
        }

        /// <summary>Design-kit switch: toggle_off background with the toggle_on sprite shown when on.</summary>
        public static Toggle Toggle(Transform parent, string name)
        {
            var go = Go(name, parent);
            RT(go).sizeDelta = new Vector2(96, 48);
            var toggle = go.AddComponent<Toggle>();
            var bg = Image(go.transform, "Background", Style.toggleOff, Color.white);
            bg.raycastTarget = true;
            bg.preserveAspect = false;
            Stretch(RT(bg));
            var on = Image(bg.transform, "On", Style.toggleOn, Color.white);
            on.preserveAspect = false;
            Stretch(RT(on));
            toggle.targetGraphic = bg;
            toggle.graphic = on;
            toggle.isOn = true;
            var colors = toggle.colors;
            colors.highlightedColor = new Color(0.8f, 1f, 1f);
            colors.selectedColor = new Color(0.8f, 1f, 1f);
            toggle.colors = colors;
            go.AddComponent<UIButtonFX>().selectedScale = 1.08f;
            Layout(toggle, 96, 48);
            return toggle;
        }

        public static UISelector Selector(Transform parent, string name, float width)
        {
            var go = Go(name, parent);
            RT(go).sizeDelta = new Vector2(width, 60);
            var bg = go.AddComponent<Image>();
            var selector = go.AddComponent<UISelector>();
            ApplyButtonVisuals(selector, bg, ButtonStyle.Secondary);
            var prev = IconButton(go.transform, "Previous", "arrow_left", new Vector2(52, 52));
            Place(RT(prev), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(52, 52));
            var next = IconButton(go.transform, "Next", "arrow_right", new Vector2(52, 52));
            Place(RT(next), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(52, 52));
            foreach (var b in new[] { prev, next })
            {
                SetNavigationNone(b);
                Object.DestroyImmediate(b.GetComponent<LayoutElement>());
            }
            var value = Text(go.transform, "Value", null, 28, GameColors.Text, TextAlignmentOptions.Center);
            Stretch(RT(value), 60, 60, 0, 4);
            var loc = value.gameObject.AddComponent<LocalizedText>();
            loc.mirrorAlignment = false;
            selector.valueText = loc;
            selector.previousButton = prev;
            selector.nextButton = next;
            go.AddComponent<UIButtonFX>().clickSound = false;
            Layout(selector, width, 60);
            return selector;
        }

        /// <summary>Full-screen panel root (CanvasGroup + UIPanel + optional dim) with a centred window.</summary>
        public static UIPanel Panel(Transform parent, string name, Vector2 windowSize, bool dim, out RectTransform window,
            Sprite windowSprite = null, Color? windowColor = null)
        {
            var root = Go(name, parent);
            Stretch(RT(root));
            root.AddComponent<CanvasGroup>();
            var panel = root.AddComponent<UIPanel>();
            if (dim)
            {
                var d = FullScreenImage(root.transform, "Dim", Style.white, DimColor, true);
                d.raycastTarget = true;
            }
            var win = Image(root.transform, "Window", windowSprite ?? Style.dialog, windowColor ?? Color.white, true);
            win.raycastTarget = true;
            window = RT(win);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, windowSize);
            panel.window = window;
            return panel;
        }

        public static Image Divider(Transform parent, float width)
        {
            var d = Image(parent, "Divider", Style.divider, Color.white);
            d.preserveAspect = false;
            Layout(d, width, 4);
            return d;
        }

        public static RectOffset Pad(int l, int r, int t, int b) => new RectOffset(l, r, t, b);

        public static void SetNavigationNone(Selectable s)
        {
            var nav = s.navigation;
            nav.mode = Navigation.Mode.None;
            s.navigation = nav;
        }

        public static void MarkDirty(Object o) => EditorUtility.SetDirty(o);
    }
}
