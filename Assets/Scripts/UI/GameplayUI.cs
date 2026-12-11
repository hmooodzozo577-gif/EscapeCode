using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// In-level UI manager (one prefab shared by all five levels): HUD, level intro card, pause menu,
    /// settings, confirmation, failure and level-complete overlays.
    /// </summary>
    public class GameplayUI : MonoBehaviour
    {
        public HUDController hud;

        [Header("Intro")]
        public UIPanel introPanel;
        public LocalizedText introLevelLabel;
        public LocalizedText introTitle;
        public LocalizedText introText;

        [Header("Pause")]
        public UIPanel pausePanel;
        public Button resumeButton;
        public Button restartButton;
        public Button pauseSettingsButton;
        public Button pauseMenuButton;

        [Header("Failure")]
        public UIPanel failurePanel;
        public LocalizedText failureReason;
        public LocalizedText failureTip;
        public Button retryButton;
        public Button failureMenuButton;

        [Header("Complete")]
        public UIPanel completePanel;
        public LocalizedText completeTitle;
        public LocalizedText completeSubtitle;
        public LocalizedText completeStats;
        public LocalizedText nextLabel;
        public Button nextButton;
        public Button replayButton;
        public Button completeMenuButton;

        [Header("Shared")]
        public SettingsPanel settings;
        public ConfirmDialog confirm;

        LevelManager level;

        void Awake()
        {
            Wire(resumeButton, () => level.Resume());
            Wire(restartButton, () => level.Restart());
            Wire(pauseSettingsButton, OpenSettings);
            Wire(pauseMenuButton, () => confirm.Show("pause.confirm_menu", () => level.QuitToMenu()));
            Wire(retryButton, () => level.Restart());
            Wire(failureMenuButton, () => level.QuitToMenu());
            Wire(nextButton, () => level.GoToNext());
            Wire(replayButton, () => level.Replay());
            Wire(completeMenuButton, () => level.QuitToMenu());
        }

        static void Wire(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.AddListener(a);
        }

        public void Bind(LevelManager lm)
        {
            level = lm;
            foreach (var p in new[] { introPanel, pausePanel, failurePanel, completePanel })
                if (p != null) p.Hide(true);
            if (settings != null && settings.panel != null) settings.panel.Hide(true);
            if (confirm != null && confirm.panel != null) confirm.panel.Hide(true);
            if (pausePanel != null) pausePanel.onCancel = () => level.Resume();
            if (hud != null) hud.Bind(lm);
        }

        public void ShowIntro(int number, string titleKey, string introKey)
        {
            introLevelLabel.SetKey("level.label", number);
            introTitle.SetKey(titleKey);
            introText.SetKey(introKey);
            introPanel.Show();
        }

        public void HideIntro()
        {
            if (introPanel != null && introPanel.IsOpen) introPanel.Hide();
        }

        public void ShowPause()
        {
            pausePanel.Show();
        }

        public void HidePause()
        {
            if (confirm != null && confirm.IsOpen) confirm.panel.Hide(true);
            if (settings != null && settings.panel.IsOpen) settings.panel.Hide(true);
            pausePanel.Hide();
        }

        public bool IsPauseRootOpen => UIPanel.Top == pausePanel;

        /// <summary>Escape while paused: close the top sub-panel, or resume from the pause root.</summary>
        public void HandlePauseCancel()
        {
            var top = UIPanel.Top;
            if (top == null || top == pausePanel) level.Resume();
            else top.onCancel?.Invoke();
        }

        void OpenSettings()
        {
            settings.onBack = () => pausePanel.SelectDefault();
            settings.Open(false);
        }

        public void ShowFailure(FailReason reason)
        {
            failureReason.SetKey(reason == FailReason.Drone ? "fail.reason.drone" : "fail.reason.time");
            if (failureTip != null) failureTip.SetKey(reason == FailReason.Drone ? "fail.tip.drone" : "fail.tip.time");
            failurePanel.onCancel = () => level.Restart();
            failurePanel.Show();
        }

        public void ShowComplete(int number, bool final)
        {
            completeTitle.SetKey(final ? "complete.final_title" : "complete.title");
            if (final) completeSubtitle.SetKey("complete.final_subtitle");
            else completeSubtitle.SetKey("complete.subtitle", number);
            nextLabel.SetKey(final ? "complete.escape" : "complete.next");
            if (completeStats != null && level != null)
            {
                int secs = Mathf.FloorToInt(level.PlayTime);
                string time = $"{secs / 60:00}:{secs % 60:00}";
                var o = level.objectives;
                if (o != null && o.requiredChips > 0) completeStats.SetKey("complete.stats", o.CollectedChips, o.requiredChips, time);
                else completeStats.SetKey("complete.stats_time", time);
            }
            completePanel.onCancel = () => level.QuitToMenu();
            completePanel.Show();
        }

        public void ShowHint(string key)
        {
            if (hud != null) hud.ShowHint(key);
        }

        public void RefreshObjective()
        {
            if (hud != null) hud.RefreshObjective();
        }
    }
}
