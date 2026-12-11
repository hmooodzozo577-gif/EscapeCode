using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Main menu: Play (story intro on a fresh save, otherwise continue from the first unfinished unlocked
    /// level), Level Select, Settings and Quit (with confirmation). Full keyboard and mouse support.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public UIPanel mainPanel;
        public Button playButton;
        public Button levelSelectButton;
        public Button settingsButton;
        public Button quitButton;
        public Button languageButton;
        public LocalizedText continueLabel;

        public LevelSelectController levelSelect;
        public SettingsPanel settings;
        public ConfirmDialog confirm;

        [Header("Story")]
        public UIPanel storyPanel;
        public Button storyBeginButton;
        public Button storySkipButton;

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(OpenLevelSelect);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (quitButton != null) quitButton.onClick.AddListener(AskQuit);
            if (languageButton != null) languageButton.onClick.AddListener(() =>
                LocalizationManager.SetLanguage(LocalizationManager.IsRTL ? Language.English : Language.Arabic));
            if (storyBeginButton != null) storyBeginButton.onClick.AddListener(BeginStory);
            if (storySkipButton != null) storySkipButton.onClick.AddListener(BeginStory);
            SaveManager.Changed += RefreshContinue;
        }

        void OnDestroy() => SaveManager.Changed -= RefreshContinue;

        void Start()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(Music.Menu);
            foreach (var p in new[] { storyPanel, levelSelect != null ? levelSelect.panel : null, settings != null ? settings.panel : null, confirm != null ? confirm.panel : null })
                if (p != null) p.Hide(true);
            if (GameManager.OpenLevelSelectOnMenu)
            {
                GameManager.OpenLevelSelectOnMenu = false;
                mainPanel.Hide(true);
                OpenLevelSelect();
            }
            else
            {
                ShowMain();
            }
        }

        void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsTransitioning || GameManager.Instance.AutoTestActive)) return;
            var input = InputReader.Instance;
            if (input == null || !input.PausePressed) return;
            var top = UIPanel.Top;
            if (top == null || top == mainPanel) AskQuit();
            else top.onCancel?.Invoke();
        }

        public void ShowMain()
        {
            mainPanel.onCancel = AskQuit;
            mainPanel.Show();
            RefreshContinue();
        }

        void RefreshContinue()
        {
            if (continueLabel == null) return;
            int next = SaveManager.ContinueLevel();
            if (!SaveManager.HasAnyProgress) continueLabel.SetKey("menu.new_game_hint");
            else if (next > 0) continueLabel.SetKey("menu.continue_hint", next);
            else continueLabel.SetKey("menu.all_complete");
        }

        public void Play()
        {
            if (!SaveManager.HasAnyProgress && !SaveManager.Data.hasSeenStory)
            {
                OpenStory();
                return;
            }
            int next = SaveManager.ContinueLevel();
            if (next > 0) GameManager.Instance.LoadLevel(next);
            else OpenLevelSelect();
        }

        public void OpenStory()
        {
            mainPanel.Hide();
            storyPanel.onCancel = () =>
            {
                storyPanel.Hide();
                ShowMain();
            };
            storyPanel.Show();
        }

        void BeginStory()
        {
            SaveManager.Data.hasSeenStory = true;
            SaveManager.Save();
            GameManager.Instance.LoadLevel(1);
        }

        public void OpenLevelSelect()
        {
            if (mainPanel.IsOpen) mainPanel.Hide();
            levelSelect.onBack = ShowMain;
            levelSelect.Open();
        }

        public void OpenSettings()
        {
            mainPanel.Hide();
            settings.onBack = ShowMain;
            settings.Open(true);
        }

        public void AskQuit()
        {
            if (confirm.IsOpen) return;
            confirm.Show("menu.quit_confirm", GameManager.QuitGame);
        }
    }
}
