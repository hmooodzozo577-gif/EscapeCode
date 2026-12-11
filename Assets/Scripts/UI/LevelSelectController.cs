using System;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>Five level cards. Locked levels cannot be selected; completed levels can be replayed.</summary>
    public class LevelSelectController : MonoBehaviour
    {
        public UIPanel panel;
        public LevelCard[] cards = new LevelCard[0];
        public Button backButton;

        public Action onBack;

        void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(Back);
            foreach (var card in cards)
            {
                if (card == null || card.button == null) continue;
                int n = card.levelNumber;
                card.button.onClick.AddListener(() => Select(n));
            }
        }

        public void Open()
        {
            Refresh();
            Selectable first = backButton;
            foreach (var card in cards)
            {
                if (card != null && card.Unlocked)
                {
                    first = card.button;
                    if (!card.Completed) break;
                }
            }
            panel.defaultSelection = first;
            panel.onCancel = Back;
            panel.Show();
        }

        public void Refresh()
        {
            foreach (var card in cards)
                if (card != null) card.Refresh();
        }

        void Select(int number)
        {
            if (!SaveManager.IsUnlocked(number) || GameManager.Instance == null) return;
            GameManager.Instance.LoadLevel(number);
        }

        public void Back()
        {
            panel.Hide();
            onBack?.Invoke();
        }
    }
}
