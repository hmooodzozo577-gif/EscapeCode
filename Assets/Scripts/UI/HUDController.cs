using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// In-game HUD laid out as in the design package mockup: level badge with title and chip counter
    /// (top-left), countdown box and pause button (top-right), contextual notification (top-centre),
    /// objective bar (bottom-centre), movement keys (Level 1 only) and a red danger vignette (last 5 s).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public LocalizedText levelLabel;
        public LocalizedText levelTitle;
        public GameObject chipGroup;
        public TMP_Text chipCount;
        public LocalizedText objectiveLabel;
        public GameObject timerGroup;
        public Image timerFrame;
        public TMP_Text timerText;
        public Image timerIcon;
        public RectTransform timerPulseTarget;
        public Button pauseButton;
        public CanvasGroup hintGroup;
        public LocalizedText hintLabel;
        public GameObject keyHints;
        public CanvasGroup dangerVignette;

        LevelManager level;
        float hintTimer;
        int lastShownSecond = -1;

        static readonly Color Yellow = new Color(1f, 0.83f, 0.35f);

        public void Bind(LevelManager lm)
        {
            level = lm;
            if (levelLabel != null) levelLabel.SetKey("level.label", lm.levelNumber);
            if (levelTitle != null) levelTitle.SetKey(lm.titleKey);
            if (chipGroup != null) chipGroup.SetActive(lm.objectives != null && lm.objectives.requiredChips > 0);
            if (keyHints != null) keyHints.SetActive(lm.levelNumber == 1);
            bool hasTimer = lm.timer != null;
            if (timerGroup != null) timerGroup.SetActive(hasTimer);
            if (hasTimer)
            {
                lm.timer.Tick += UpdateTimer;
                UpdateTimer(lm.timer.Remaining);
            }
            if (pauseButton != null) pauseButton.onClick.AddListener(() => { if (level != null) level.Pause(); });
            if (hintGroup != null) hintGroup.alpha = 0f;
            if (dangerVignette != null) dangerVignette.alpha = 0f;
            RefreshObjective();
        }

        void OnDestroy()
        {
            if (level != null && level.timer != null) level.timer.Tick -= UpdateTimer;
        }

        public void RefreshObjective()
        {
            if (level == null || level.objectives == null) return;
            var o = level.objectives;
            if (chipCount != null) chipCount.text = $"{o.CollectedChips}/{o.requiredChips}";
            bool gateOpen = false;
            foreach (var g in level.gates) if (g != null && g.IsOpen) gateOpen = true;
            if (objectiveLabel == null) return;
            string levelKey = $"level{level.levelNumber}.objective";
            if (gateOpen) objectiveLabel.SetKey("objective.exit");
            else if (LocalizationManager.HasKey(levelKey)) objectiveLabel.SetKey(levelKey);
            else
            {
                string key = o.CurrentObjectiveKey(out object[] args);
                objectiveLabel.SetKey(key, args);
            }
        }

        void UpdateTimer(float remaining)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            if (seconds == lastShownSecond || timerText == null) return;
            lastShownSecond = seconds;
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        public void ShowHint(string key, float duration = 4f)
        {
            if (hintLabel == null || hintGroup == null) return;
            hintLabel.SetKey(key);
            hintTimer = duration;
        }

        void Update()
        {
            if (hintGroup != null)
            {
                hintTimer -= Time.unscaledDeltaTime;
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintTimer > 0f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            }
            if (level == null || level.timer == null || timerText == null) return;
            var t = level.timer;
            bool active = level.State != LevelState.Completed;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            Color accent = !active ? GameColors.Cyan
                : t.InCritical ? Color.Lerp(GameColors.Red, Color.white, pulse * 0.35f)
                : t.InWarning ? Yellow
                : GameColors.Cyan;
            timerText.color = t.InWarning && active ? accent : GameColors.Text;
            if (timerIcon != null) timerIcon.color = accent;
            if (timerFrame != null) timerFrame.color = t.InWarning && active ? accent : Color.white;
            if (timerPulseTarget != null) timerPulseTarget.localScale = Vector3.one * (1f + (t.InCritical && active ? 0.06f * pulse : 0f));
            if (dangerVignette != null)
            {
                float target = t.InDanger && active && level.State == LevelState.Playing ? 0.45f + 0.45f * pulse : 0f;
                dangerVignette.alpha = Mathf.MoveTowards(dangerVignette.alpha, target, Time.unscaledDeltaTime * 3f);
            }
        }
    }
}
