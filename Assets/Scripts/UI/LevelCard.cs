using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>One level-select card: number, localized title, preview, locked/available/completed state.</summary>
    public class LevelCard : MonoBehaviour
    {
        public int levelNumber = 1;
        public Button button;
        public Image background;
        public Sprite unlockedSprite;
        public Sprite lockedSprite;
        public Sprite completedSprite;
        public Image preview;
        public LocalizedText numberLabel;
        public LocalizedText titleLabel;
        public LocalizedText statusLabel;
        public Image statusIcon;
        public GameObject lockOverlay;
        public Sprite lockIcon;
        public Sprite checkIcon;
        public Sprite playIcon;

        public bool Unlocked => SaveManager.IsUnlocked(levelNumber);
        public bool Completed => SaveManager.IsCompleted(levelNumber);

        public void Refresh()
        {
            bool unlocked = Unlocked;
            bool completed = Completed;
            if (button != null) button.interactable = unlocked;
            if (background != null)
            {
                var s = completed ? completedSprite : unlocked ? unlockedSprite : lockedSprite;
                if (s != null) background.sprite = s;
            }
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (preview != null) preview.color = unlocked ? Color.white : new Color(0.35f, 0.4f, 0.5f, 1f);
            if (numberLabel != null) numberLabel.SetKey("level.label", levelNumber);
            if (statusLabel != null)
                statusLabel.SetKey(completed ? "levelselect.completed" : unlocked ? "levelselect.available" : "levelselect.locked");
            if (statusIcon != null)
            {
                statusIcon.sprite = completed ? checkIcon : unlocked ? playIcon : lockIcon;
                statusIcon.color = completed ? GameColors.Gold : unlocked ? GameColors.Cyan : GameColors.TextDim;
            }
            if (statusLabel != null && statusLabel.Label != null)
                statusLabel.Label.color = completed ? GameColors.Gold : unlocked ? GameColors.Cyan : GameColors.TextDim;
        }
    }
}
