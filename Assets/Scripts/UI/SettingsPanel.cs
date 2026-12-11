using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Language, master/music/SFX volume, fullscreen and resolution settings, plus Reset Progress
    /// (main menu only). Changes apply immediately and are saved locally.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public UIPanel panel;
        public UISelector language;
        public Slider masterSlider;
        public Slider musicSlider;
        public Slider sfxSlider;
        public TMP_Text masterValue;
        public TMP_Text musicValue;
        public TMP_Text sfxValue;
        public Toggle fullscreenToggle;
        public UISelector resolution;
        public GameObject resetRow;
        public Button resetButton;
        public Button backButton;
        public LocalizedText statusLabel;
        public ConfirmDialog confirm;

        public Action onBack;

        readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        bool dirty;

        void Awake()
        {
            if (language != null) language.ValueChanged += i => LocalizationManager.SetLanguage(i == 1 ? Language.Arabic : Language.English);
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { SaveManager.Data.masterVolume = v; ApplyAudio(); });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { SaveManager.Data.musicVolume = v; ApplyAudio(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v =>
            {
                SaveManager.Data.sfxVolume = v;
                ApplyAudio();
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UIHover);
            });
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(v =>
            {
                SaveManager.Data.fullscreen = v;
                ApplyDisplay();
            });
            if (resolution != null) resolution.ValueChanged += i =>
            {
                if (i < 0 || i >= resolutions.Count) return;
                SaveManager.Data.resolutionWidth = resolutions[i].x;
                SaveManager.Data.resolutionHeight = resolutions[i].y;
                ApplyDisplay();
            };
            if (resetButton != null) resetButton.onClick.AddListener(AskReset);
            if (backButton != null) backButton.onClick.AddListener(Back);
            if (panel != null) panel.onCancel = Back;
        }

        public void Open(bool allowReset)
        {
            if (resetRow != null) resetRow.SetActive(allowReset);
            if (statusLabel != null) statusLabel.SetLiteral("");
            LoadValues();
            panel.onCancel = Back;
            panel.Show();
        }

        void LoadValues()
        {
            var d = SaveManager.Data;
            if (language != null)
                language.SetOptions(new List<string> { "lang.en", "lang.ar" }, true, LocalizationManager.IsRTL ? 1 : 0);
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(d.masterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(d.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(d.sfxVolume);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(d.fullscreen);
            UpdateValueLabels();
            BuildResolutions();
        }

        void BuildResolutions()
        {
            resolutions.Clear();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                float aspect = r.height > 0 ? (float)r.width / r.height : 0f;
                if (r.width >= 1024 && Mathf.Abs(aspect - 16f / 9f) < 0.04f && !resolutions.Contains(v)) resolutions.Add(v);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (resolutions.Count == 0) resolutions.Add(current);
            resolutions.Sort((a, b) => (a.x * 10000 + a.y).CompareTo(b.x * 10000 + b.y));
            var saved = new Vector2Int(SaveManager.Data.resolutionWidth, SaveManager.Data.resolutionHeight);
            int index = resolutions.IndexOf(saved);
            if (index < 0) index = resolutions.IndexOf(current);
            if (index < 0) index = resolutions.Count - 1;
            var labels = new List<string>();
            foreach (var r in resolutions) labels.Add($"{r.x} × {r.y}");
            if (resolution != null) resolution.SetOptions(labels, false, index);
        }

        void ApplyAudio()
        {
            dirty = true;
            if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
            UpdateValueLabels();
        }

        void ApplyDisplay()
        {
            dirty = true;
            if (GameManager.Instance != null) GameManager.Instance.ApplyDisplaySettings();
        }

        void UpdateValueLabels()
        {
            var d = SaveManager.Data;
            if (masterValue != null) masterValue.text = Mathf.RoundToInt(d.masterVolume * 100f) + "%";
            if (musicValue != null) musicValue.text = Mathf.RoundToInt(d.musicVolume * 100f) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(d.sfxVolume * 100f) + "%";
        }

        void AskReset()
        {
            if (confirm == null) return;
            confirm.Show("settings.reset_confirm", () =>
            {
                SaveManager.ResetProgress();
                if (statusLabel != null) statusLabel.SetKey("settings.reset_done");
            });
        }

        public void Back()
        {
            if (confirm != null && confirm.IsOpen)
            {
                confirm.Cancel();
                return;
            }
            SaveIfDirty();
            panel.Hide();
            onBack?.Invoke();
        }

        void SaveIfDirty()
        {
            if (!dirty) return;
            dirty = false;
            SaveManager.Save();
        }

        void OnEnable() => LocalizationManager.LanguageChanged += SyncLanguageSelector;

        void OnDisable()
        {
            LocalizationManager.LanguageChanged -= SyncLanguageSelector;
            SaveIfDirty();
        }

        /// <summary>Keeps the selector correct when the language is changed from elsewhere.</summary>
        void SyncLanguageSelector()
        {
            int wanted = LocalizationManager.IsRTL ? 1 : 0;
            if (language != null && language.Index != wanted)
                language.SetOptions(new List<string> { "lang.en", "lang.ar" }, true, wanted);
        }
    }
}
