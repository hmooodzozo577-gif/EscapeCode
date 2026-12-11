using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Persistent bootstrap created automatically before the first scene loads (works when pressing Play in
    /// any scene). Owns the save, localization, audio and input services and performs faded scene changes.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Skip the level intro card on the next level load (used by Restart / Retry).</summary>
        public static bool SkipNextIntro;
        /// <summary>Open the level-select panel when the main menu loads.</summary>
        public static bool OpenLevelSelectOnMenu;

        public GameConfig Config { get; private set; }
        public bool IsTransitioning { get; private set; }
        public bool AutoTestActive { get; set; }

        CanvasGroup fadeGroup;
        const float FadeTime = 0.25f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[EscapeCode Systems]");
            DontDestroyOnLoad(go);
            go.AddComponent<InputReader>();
            go.AddComponent<AudioManager>();
            Instance = go.AddComponent<GameManager>();
            Instance.Initialize();
        }

        void Initialize()
        {
            Config = Resources.Load<GameConfig>("GameConfig");
            if (Config == null)
            {
                Debug.LogError("[EscapeCode] Resources/GameConfig.asset is missing. Run EscapeCode > Build Everything in the editor.");
                Config = ScriptableObject.CreateInstance<GameConfig>();
            }
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            SaveManager.Load();
            LocalizationManager.Initialize(Config.localizationTable, SaveManager.Data.language);
            AudioManager.Instance.Initialize(Config.audio);
            CreateFadeOverlay();
            var args = Environment.GetCommandLineArgs();
            bool autoTest = Array.Exists(args, a => a == "-autotest");
            bool recordDemo = Array.Exists(args, a => a == "-recordDemo");
            if (autoTest)
            {
                AutoTestActive = true;
                gameObject.AddComponent<AutoTestRunner>();
            }
            else if (recordDemo)
            {
                AutoTestActive = true; // keyboard input cannot interfere with the scripted playthrough
                gameObject.AddComponent<DemoRecorder>();
            }
            else
            {
                ApplyDisplaySettings();
            }
        }

        void CreateFadeOverlay()
        {
            var canvasGo = new GameObject("FadeCanvas", typeof(Canvas), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            fadeGroup = canvasGo.GetComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            var img = new GameObject("Black", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 1f);
        }

        // ------------------------------------------------------------------ scene flow
        public void LoadScene(string sceneName)
        {
            if (IsTransitioning) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            IsTransitioning = true;
            fadeGroup.blocksRaycasts = true;
            yield return Fade(0f, 1f);
            Time.timeScale = 1f;
            InputReader.OverrideMove = null;
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            yield return Fade(1f, 0f);
            fadeGroup.blocksRaycasts = false;
            IsTransitioning = false;
        }

        IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < FadeTime)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(from, to, t / FadeTime);
                yield return null;
            }
            fadeGroup.alpha = to;
        }

        public void LoadLevel(int number)
        {
            var info = Config.GetLevel(number);
            LoadScene(info != null ? info.sceneName : SceneNames.Level(number));
        }

        public void RestartLevel()
        {
            SkipNextIntro = true;
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadMainMenu(bool openLevelSelect = false)
        {
            OpenLevelSelectOnMenu = openLevelSelect;
            LoadScene(SceneNames.MainMenu);
        }

        public void LoadVictory() => LoadScene(SceneNames.Victory);

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ display
        public void ApplyDisplaySettings()
        {
            if (Application.isEditor) return;
            var d = SaveManager.Data;
            var mode = d.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            int w = d.resolutionWidth, h = d.resolutionHeight;
            if (w <= 0 || h <= 0)
            {
                if (d.fullscreen)
                {
                    w = Screen.currentResolution.width;
                    h = Screen.currentResolution.height;
                }
                else
                {
                    w = Mathf.Min(1600, Screen.currentResolution.width);
                    h = Mathf.Min(900, Screen.currentResolution.height);
                }
            }
            Screen.SetResolution(w, h, mode);
        }
    }
}
