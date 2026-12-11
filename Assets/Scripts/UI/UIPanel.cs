using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Fading overlay/menu panel with a simple open-panel stack. Only the top panel is interactable, so
    /// keyboard navigation never escapes into a panel underneath. Escape calls <see cref="onCancel"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanel : MonoBehaviour
    {
        public Selectable defaultSelection;
        [Tooltip("Optional child that pops in with a small scale animation.")]
        public RectTransform window;
        public float fadeDuration = 0.16f;

        public Action onCancel;

        public static readonly List<UIPanel> Stack = new List<UIPanel>();

        CanvasGroup group;
        Coroutine routine;

        public bool IsOpen { get; private set; }

        public static UIPanel Top
        {
            get
            {
                for (int i = Stack.Count - 1; i >= 0; i--)
                    if (Stack[i] != null && Stack[i].isActiveAndEnabled && Stack[i].IsOpen) return Stack[i];
                return null;
            }
        }

        CanvasGroup Group
        {
            get
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                return group;
            }
        }

        public void Show()
        {
            var previous = Top;
            if (previous != null && previous != this) previous.SetInteractable(false);
            gameObject.SetActive(true);
            IsOpen = true;
            Stack.Remove(this);
            Stack.Add(this);
            SetInteractable(true);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Animate(true));
            SelectDefault();
        }

        public void Hide(bool instant = false)
        {
            bool wasTop = Top == this;
            IsOpen = false;
            Stack.Remove(this);
            if (gameObject.activeSelf)
            {
                Group.interactable = false;
                Group.blocksRaycasts = false;
                if (instant || !isActiveAndEnabled)
                {
                    gameObject.SetActive(false);
                }
                else
                {
                    if (routine != null) StopCoroutine(routine);
                    routine = StartCoroutine(Animate(false));
                }
            }
            var next = Top;
            if (wasTop && next != null)
            {
                next.SetInteractable(true);
                next.SelectDefault();
            }
        }

        public void SetInteractable(bool value)
        {
            Group.interactable = value;
            Group.blocksRaycasts = value;
        }

        public void SelectDefault()
        {
            var es = EventSystem.current;
            if (es == null) return;
            if (defaultSelection != null && defaultSelection.isActiveAndEnabled && defaultSelection.IsInteractable())
            {
                UIButtonFX.SuppressSound = true;
                es.SetSelectedGameObject(null);
                es.SetSelectedGameObject(defaultSelection.gameObject);
                UIButtonFX.SuppressSound = false;
            }
        }

        IEnumerator Animate(bool show)
        {
            float from = show ? 0f : Group.alpha;
            float to = show ? 1f : 0f;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeDuration);
                Group.alpha = Mathf.Lerp(from, to, k);
                if (window != null)
                {
                    float s = show ? Mathf.Lerp(0.94f, 1f, 1f - (1f - k) * (1f - k)) : Mathf.Lerp(1f, 0.97f, k);
                    window.localScale = Vector3.one * s;
                }
                yield return null;
            }
            Group.alpha = to;
            if (window != null) window.localScale = Vector3.one;
            if (!show) gameObject.SetActive(false);
            routine = null;
        }

        void OnDisable()
        {
            IsOpen = false;
            Stack.Remove(this);
        }
    }
}
