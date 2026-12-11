using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// "&lt; value &gt;" option selector (language, resolution). Left/Right keys or the arrow buttons change
    /// the value; Enter/Space advances. Options can be localization keys or literal strings.
    /// </summary>
    public class UISelector : Selectable, ISubmitHandler
    {
        public LocalizedText valueText;
        public Button previousButton;
        public Button nextButton;
        public List<string> options = new List<string>();
        public bool optionsAreKeys;

        public int Index { get; private set; }
        public event Action<int> ValueChanged;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying) return;
            if (previousButton != null) previousButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(List<string> newOptions, bool keys, int index)
        {
            options = newOptions ?? new List<string>();
            optionsAreKeys = keys;
            Index = options.Count == 0 ? 0 : Mathf.Clamp(index, 0, options.Count - 1);
            RefreshLabel();
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Step(-1);
            else if (eventData.moveDir == MoveDirection.Right) Step(1);
            else base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => Step(1);

        public void Step(int delta)
        {
            if (!IsInteractable() || options.Count == 0) return;
            Index = (Index + delta + options.Count) % options.Count;
            RefreshLabel();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UIClick, 0.8f);
            ValueChanged?.Invoke(Index);
        }

        void RefreshLabel()
        {
            if (valueText == null || options.Count == 0) return;
            if (optionsAreKeys) valueText.SetKey(options[Index]);
            else valueText.SetLiteral(options[Index]);
        }
    }
}
