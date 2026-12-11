using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeCode
{
    /// <summary>
    /// End-to-end QA run inside the real Windows build: start with "EscapeCode.exe -autotest
    /// [-autotestOutput DIR]". It visits every menu in both languages, plays all five levels with the
    /// autopilot, checks failure / pause / restart / persistence, captures screenshots of the running game,
    /// writes autotest_report.md + .json and quits. A separate save profile keeps real progress untouched.
    /// </summary>
    public class AutoTestRunner : MonoBehaviour
    {
        class Record
        {
            public string name;
            public bool passed;
            public string details;
        }

        [Serializable]
        class JsonRecord
        {
            public string name;
            public bool passed;
            public string details;
        }

        [Serializable]
        class JsonReport
        {
            public string startedUtc;
            public string unityVersion;
            public string resolution;
            public int passed;
            public int failed;
            public int consoleErrors;
            public List<JsonRecord> results = new List<JsonRecord>();
            public List<string> screenshots = new List<string>();
            public List<string> errorSamples = new List<string>();
        }

        const string TestSaveFile = "escapecode_autotest_save.json";

        readonly List<Record> records = new List<Record>();
        readonly List<string> screenshots = new List<string>();
        readonly List<string> errorSamples = new List<string>();
        string outputDir;
        int consoleErrors;
        DateTime started;

        void Awake()
        {
            Application.logMessageReceived += OnLog;
            started = DateTime.UtcNow;
            outputDir = ArgValue("-autotestOutput") ?? Path.Combine(Application.persistentDataPath, "autotest");
            Directory.CreateDirectory(outputDir);
            Directory.CreateDirectory(Path.Combine(outputDir, "screenshots"));
            SaveManager.UseProfile(TestSaveFile, true);
            LocalizationManager.SetLanguage(Language.English, false);
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            consoleErrors++;
            if (errorSamples.Count < 15) errorSamples.Add($"{type}: {condition}");
        }

        static string ArgValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        void Add(string name, bool passed, string details = "")
        {
            records.Add(new Record { name = name, passed = passed, details = details });
            Debug.Log($"[AutoTest] {(passed ? "PASS" : "FAIL")} {name} {details}");
        }

        IEnumerator Start()
        {
            yield return WaitForScene(SceneNames.MainMenu, 20f);
            yield return Wait(1.5f);
            yield return MenuTests();
            for (int n = 1; n <= SaveData.LevelCount; n++) yield return PlayLevel(n);
            ProgressTests();
            yield return DroneFailureTest();
            yield return DroneSightTests();
            yield return TimerFailureTest();
            yield return PauseTests();
            yield return WallTests();
            yield return RestartTests();
            yield return ArabicGameplayShots();
            yield return VictoryTest();
            SettingsPersistenceTest();
            AudioTest();
            WriteReport();
            SaveManager.UseProfile(SaveManager.DefaultFileName, false);
            try { File.Delete(Path.Combine(Application.persistentDataPath, TestSaveFile)); } catch { /* ignore */ }
            yield return Wait(0.5f);
            Application.Quit();
        }

        // ------------------------------------------------------------------ menus
        IEnumerator MenuTests()
        {
            var menu = FindAnyObjectByType<MainMenuController>();
            Add("Game starts at the main menu", menu != null && SceneManager.GetActiveScene().name == SceneNames.MainMenu,
                $"scene={SceneManager.GetActiveScene().name}");
            if (menu == null) yield break;
            Add("Main menu panel open", menu.mainPanel.IsOpen);
            yield return Shot("01_main_menu_en");

            menu.Play(); // fresh profile -> story panel
            yield return Wait(0.6f);
            Add("Play on a new save shows the story intro", menu.storyPanel.IsOpen);
            yield return Shot("02_story_intro_en");
            menu.storyPanel.onCancel?.Invoke();
            yield return Wait(0.4f);
            Add("Story panel closes back to main menu", !menu.storyPanel.IsOpen && menu.mainPanel.IsOpen);

            menu.OpenSettings();
            yield return Wait(0.6f);
            Add("Settings panel opens", menu.settings.panel.IsOpen);
            yield return Shot("03_settings_en");

            LocalizationManager.SetLanguage(Language.Arabic, false);
            yield return Wait(0.6f);
            string settingsTitle = menu.settings.panel.window.GetComponentInChildren<TMPro.TMP_Text>(true).text;
            Add("Language switch to Arabic updates the open panel live", LocalizationManager.IsRTL && ContainsPresentationForms(settingsTitle),
                $"settings title='{settingsTitle}'");
            Add("Language selector follows the active language", menu.settings.language.Index == 1);
            yield return Shot("04_settings_ar");
            menu.settings.Back();
            yield return Wait(0.5f);
            string playLabel = menu.playButton.GetComponentInChildren<TMPro.TMP_Text>(true).text;
            Add("Main menu shows Arabic after switching", ContainsPresentationForms(playLabel), $"play label='{playLabel}'");
            yield return Shot("05_main_menu_ar");
            menu.OpenLevelSelect();
            yield return Wait(0.6f);
            Add("Level select opens", menu.levelSelect.panel.IsOpen);
            int unlocked = 0;
            foreach (var card in menu.levelSelect.cards) if (card.button.interactable) unlocked++;
            Add("Only Level 1 unlocked on a new save", unlocked == 1, $"unlocked cards={unlocked}");
            yield return Shot("06_level_select_ar");
            LocalizationManager.SetLanguage(Language.English, false);
            yield return Wait(0.5f);
            Add("Language switch back to English", !LocalizationManager.IsRTL && LocalizationManager.Get("menu.play") == "Play");
            yield return Shot("07_level_select_en");
            menu.levelSelect.Back();
            yield return Wait(0.4f);
            Add("Level select closes back to main menu", menu.mainPanel.IsOpen);
            menu.AskQuit();
            yield return Wait(0.4f);
            Add("Quit asks for confirmation", menu.confirm.IsOpen);
            yield return Shot("08_quit_confirm_en");
            menu.confirm.Cancel();
            yield return Wait(0.3f);
        }

        static bool ContainsPresentationForms(string s)
        {
            foreach (char c in s) if (c >= 'ﹰ' && c <= '﻿') return true;
            return false;
        }

        // ------------------------------------------------------------------ levels
        IEnumerator PlayLevel(int n)
        {
            GameManager.Instance.LoadLevel(n);
            yield return WaitForLevel(n);
            var level = LevelManager.Instance;
            if (level == null)
            {
                Add($"Level {n} loads", false);
                yield break;
            }
            Add($"Level {n} loads with intro card", level.State == LevelState.Intro);
            yield return Wait(0.8f);
            yield return Shot($"level{n:00}_1_intro");
            level.BeginPlay();
            yield return Wait(0.4f);

            AutoPilotResult result = null;
            for (int attempt = 1; attempt <= 4; attempt++)
            {
                bool ignoreDrones = attempt == 4;
                SecurityDrone.IgnorePlayer = ignoreDrones;
                result = new AutoPilotResult();
                StartCoroutine(MidShot(n, attempt));
                yield return AutoPilot.Play(level, result);
                SecurityDrone.IgnorePlayer = false;
                if (result.Completed)
                {
                    string how = ignoreDrones ? " (drone contact disabled)" : "";
                    Add($"Level {n} completed by autopilot", !ignoreDrones,
                        $"attempt {attempt}{how}, {result.Steps}/{result.PlannedSteps} steps, {result.Duration:0.0}s, waits={result.SafetyWaits}, retreats={result.Retreats}");
                    break;
                }
                Debug.Log($"[AutoTest] level {n} attempt {attempt} failed: failed={result.Failed} reason={result.FailReason} err={result.Error} at {result.Where}");
                level.Restart();
                yield return WaitForLevel(n);
                level = LevelManager.Instance;
                yield return Wait(0.3f);
            }
            if (result == null || !result.Completed)
            {
                Add($"Level {n} completed by autopilot", false, result != null ? result.Error : "no result");
                yield break;
            }
            yield return Wait(1.0f);
            Add($"Level {n} completion screen shown", level.ui.completePanel.IsOpen);
            Add($"Level {n} completion saved", SaveManager.IsCompleted(n) && (n == SaveData.LevelCount || SaveManager.IsUnlocked(n + 1)));
            yield return Shot($"level{n:00}_3_complete");
        }

        IEnumerator MidShot(int n, int attempt)
        {
            if (attempt != 1) yield break;
            yield return Wait(n == 4 ? 6f : 3.5f);
            if (LevelManager.Instance != null && LevelManager.Instance.levelNumber == n && LevelManager.Instance.IsPlaying)
                yield return Shot($"level{n:00}_2_gameplay");
        }

        void ProgressTests()
        {
            bool all = true;
            for (int i = 1; i <= SaveData.LevelCount; i++) all &= SaveManager.IsCompleted(i);
            string path = SaveManager.FilePath;
            bool fileExists = File.Exists(path);
            var reloaded = SaveManager.LoadFromPath(path, out string msg);
            bool persisted = reloaded.completedLevels != null && Array.TrueForAll(reloaded.completedLevels, c => c);
            Add("Progress persists to disk", all && fileExists && persisted, $"file={Path.GetFileName(path)} load='{msg}'");
        }

        // ------------------------------------------------------------------ failure / pause / restart
        IEnumerator DroneFailureTest()
        {
            GameManager.Instance.LoadLevel(3);
            yield return WaitForLevel(3);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return Wait(1.0f);
            var drone = SecurityDrone.All.Count > 0 ? SecurityDrone.All[0] : null;
            if (drone == null)
            {
                Add("Drone collision causes failure", false, "no drone");
                yield break;
            }
            level.player.Teleport(drone.Position);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 3f) { t += Time.deltaTime; yield return null; }
            Add("Drone collision causes failure", level.State == LevelState.Failed && level.LastFailReason == FailReason.Drone);
            yield return Wait(0.6f);
            Add("Failure overlay shown (drone)", level.ui.failurePanel.IsOpen);
            yield return Shot("fail_drone_en");
        }

        IEnumerator DroneSightTests()
        {
            GameManager.Instance.LoadLevel(3);
            yield return WaitForLevel(3);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return Wait(0.6f);
            var drone = SecurityDrone.All.Count > 0 ? SecurityDrone.All[0] : null;
            if (drone == null)
            {
                Add("Drone scan cone spots ECHO", false, "no drone");
                yield break;
            }
            level.player.Teleport(drone.Position - drone.Facing * 2f);
            yield return Wait(1.0f);
            Add("ECHO behind the drone (outside its ring) is not spotted", level.State == LevelState.Playing);
            yield return Shot("level03_drone_sight_zone");
            level.player.Teleport(drone.Position + drone.Facing * 3f);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 1f) { t += Time.deltaTime; yield return null; }
            Add("Drone scan cone spots ECHO 3 tiles ahead", level.State == LevelState.Failed && level.LastFailReason == FailReason.Drone,
                $"after {t:0.00}s");
            yield return Wait(0.6f);
            yield return Shot("fail_drone_cone_en");
        }

        IEnumerator TimerFailureTest()
        {
            GameManager.Instance.LoadLevel(4);
            yield return WaitForLevel(4);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return Wait(0.5f);
            Add("Level 4 timer starts at 25 seconds", level.timer != null && level.timer.duration == 25f && level.timer.Running,
                level.timer != null ? $"remaining={level.timer.Remaining:0.0}" : "no timer");
            level.timer.SetRemaining(15.2f);
            yield return Wait(1.0f);
            Add("Timer warning (yellow + notification) at 15 seconds", level.timer.InWarning && !level.timer.InCritical);
            yield return Shot("level04_timer_15s_warning");
            level.timer.SetRemaining(9.5f);
            yield return Wait(1.0f);
            Add("Timer critical (red pulse + beep) at 10 seconds", level.timer.InCritical);
            level.timer.SetRemaining(4.6f);
            yield return Wait(1.2f);
            Add("Danger vignette in the last 5 seconds", level.timer.InDanger && level.ui.hud.dangerVignette.alpha > 0.05f,
                $"vignette alpha={level.ui.hud.dangerVignette.alpha:0.00}");
            yield return Shot("level04_timer_5s_danger");
            level.timer.SetRemaining(1.0f);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 4f) { t += Time.deltaTime; yield return null; }
            Add("Timer reaching zero causes failure", level.State == LevelState.Failed && level.LastFailReason == FailReason.Time);
            yield return Wait(0.6f);
            yield return Shot("fail_timer_en");
        }

        IEnumerator PauseTests()
        {
            GameManager.Instance.LoadLevel(4);
            yield return WaitForLevel(4);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return Wait(1.0f);
            float before = level.timer.Remaining;
            level.Pause();
            int stackSize = UIPanel.Stack.Count;
            level.Pause(); // second request must not stack another overlay
            yield return new WaitForSecondsRealtime(1.5f);
            float after = level.timer.Remaining;
            Add("Pause freezes the countdown", Mathf.Abs(before - after) < 0.01f && Time.timeScale == 0f && level.State == LevelState.Paused,
                $"before={before:0.00} after={after:0.00}");
            Add("No duplicate pause overlays", UIPanel.Stack.Count == stackSize && level.ui.pausePanel.IsOpen);
            yield return Shot("pause_menu_en");
            level.Resume();
            yield return Wait(1.0f);
            Add("Resume continues the countdown", level.timer.Remaining < after - 0.5f && level.State == LevelState.Playing);

            GameManager.Instance.LoadLevel(3);
            yield return WaitForLevel(3);
            level = LevelManager.Instance;
            level.BeginPlay();
            yield return Wait(1.0f);
            var drone = SecurityDrone.All[0];
            Vector2 p1 = drone.Position;
            level.Pause();
            yield return new WaitForSecondsRealtime(1.0f);
            Vector2 p2 = drone.Position;
            Add("Pause freezes drones", (p1 - p2).sqrMagnitude < 0.0001f, $"moved={(p1 - p2).magnitude:0.000}");
            level.Resume();
            yield return Wait(0.2f);
        }

        IEnumerator WallTests()
        {
            GameManager.Instance.LoadLevel(1);
            yield return WaitForLevel(1);
            var level = LevelManager.Instance;
            level.BeginPlay();
            InputReader.OverrideMove = Vector2Int.left;
            yield return Wait(1.2f);
            float x = level.player.Body.position.x;
            InputReader.OverrideMove = Vector2Int.zero;
            level.player.Teleport(GridUtil.CellCenter(new Vector2Int(3, 2)));
            yield return null;
            InputReader.OverrideMove = Vector2Int.up;
            yield return Wait(2.2f);
            float y = level.player.Body.position.y;
            Add("Walls stop ECHO (left wall and top wall)", x > 1.2f && x < 1.8f && y > 8.3f && y < 8.95f, $"x={x:0.00} y={y:0.00}");
            level.player.Teleport(GridUtil.CellCenter(new Vector2Int(9, 7)));
            yield return Wait(1.2f);
            float gy = level.player.Body.position.y;
            Add("A locked gate stops ECHO", gy < 8.95f && level.State == LevelState.Playing, $"y={gy:0.00}");
            InputReader.OverrideMove = null;
        }

        IEnumerator RestartTests()
        {
            GameManager.Instance.LoadLevel(1);
            yield return WaitForLevel(1);
            var level = LevelManager.Instance;
            level.BeginPlay();
            Vector2 spawn = level.player.Body.position;
            var chip = FindAnyObjectByType<CodeChip>();
            level.player.Teleport(chip.transform.position);
            yield return Wait(0.6f);
            bool collected = level.objectives.CollectedChips == 1 && level.gates[0].IsOpen;
            Add("Chip collection updates HUD objective and unlocks gate", collected,
                $"chips={level.objectives.CollectedChips} gateOpen={level.gates[0].IsOpen} hud='{level.ui.hud.chipCount.text}'");
            level.Restart();
            yield return WaitForLevel(1);
            level = LevelManager.Instance;
            yield return Wait(0.3f);
            chip = FindAnyObjectByType<CodeChip>();
            bool reset = level.objectives.CollectedChips == 0 && chip != null && chip.gameObject.activeSelf
                         && !level.gates[0].IsOpen && (level.player.Body.position - spawn).sqrMagnitude < 0.01f
                         && level.State == LevelState.Playing;
            Add("Restart resets player, chips and gate (Level 1)", reset);

            GameManager.Instance.LoadLevel(2);
            yield return WaitForLevel(2);
            level = LevelManager.Instance;
            level.BeginPlay();
            var crate = PushableCrate.All[0];
            var startCell = crate.Cell;
            bool pushed = crate.TryPush(Vector2Int.down);
            yield return Wait(0.5f);
            bool moved = pushed && crate.Cell != startCell;
            level.Restart();
            yield return WaitForLevel(2);
            yield return Wait(0.3f);
            crate = PushableCrate.All[0];
            Add("Restart resets crate position (Level 2)", moved && crate.Cell == startCell, $"pushed={moved}");
        }

        IEnumerator ArabicGameplayShots()
        {
            LocalizationManager.SetLanguage(Language.Arabic, false);
            GameManager.Instance.LoadLevel(5);
            yield return WaitForLevel(5);
            var level = LevelManager.Instance;
            yield return Wait(0.8f);
            yield return Shot("level05_intro_ar");
            level.BeginPlay();
            yield return Wait(1.5f);
            yield return Shot("level05_hud_ar");
            level.Pause();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("pause_menu_ar");
            level.ui.pauseSettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Add("Settings opens from the pause menu", level.ui.settings.panel.IsOpen);
            yield return Shot("pause_settings_ar");
            level.ui.HandlePauseCancel();
            yield return new WaitForSecondsRealtime(0.4f);
            Add("Escape closes pause settings back to pause menu", level.ui.IsPauseRootOpen);
            level.Resume();
            LocalizationManager.SetLanguage(Language.English, false);
            yield return Wait(0.3f);
        }

        IEnumerator VictoryTest()
        {
            GameManager.Instance.LoadVictory();
            yield return WaitForScene(SceneNames.Victory, 10f);
            yield return Wait(1.6f);
            yield return Shot("victory_1_escape_walk");
            yield return Wait(3.5f);
            var victory = FindAnyObjectByType<VictoryController>();
            Add("Final victory screen appears", victory != null && victory.panel.IsOpen);
            yield return Shot("victory_2_screen_en");
            LocalizationManager.SetLanguage(Language.Arabic, false);
            yield return Wait(0.5f);
            yield return Shot("victory_3_screen_ar");
            LocalizationManager.SetLanguage(Language.English, false);
            GameManager.Instance.LoadMainMenu(true);
            yield return WaitForScene(SceneNames.MainMenu, 10f);
            yield return Wait(1.0f);
            var menu = FindAnyObjectByType<MainMenuController>();
            int unlocked = 0, completed = 0;
            foreach (var card in menu.levelSelect.cards)
            {
                if (card.button.interactable) unlocked++;
                if (card.Completed) completed++;
            }
            Add("Level select shows all levels completed", unlocked == 5 && completed == 5, $"unlocked={unlocked} completed={completed}");
            yield return Shot("level_select_all_completed_en");
        }

        void SettingsPersistenceTest()
        {
            var d = SaveManager.Data;
            var backup = d.Clone();
            d.masterVolume = 0.37f;
            d.musicVolume = 0.21f;
            d.sfxVolume = 0.64f;
            d.language = "ar";
            d.fullscreen = false;
            SaveManager.Save();
            var loaded = SaveManager.LoadFromPath(SaveManager.FilePath, out _);
            bool ok = Mathf.Approximately(loaded.masterVolume, 0.37f) && Mathf.Approximately(loaded.musicVolume, 0.21f)
                      && Mathf.Approximately(loaded.sfxVolume, 0.64f) && loaded.language == "ar" && !loaded.fullscreen;
            Add("Settings persist (volumes, language, display mode)", ok);
            d.masterVolume = backup.masterVolume;
            d.musicVolume = backup.musicVolume;
            d.sfxVolume = backup.sfxVolume;
            d.language = backup.language;
            d.fullscreen = backup.fullscreen;
            SaveManager.Save();
        }

        void AudioTest()
        {
            var lib = AudioManager.Instance.Library;
            var missing = new List<string>();
            foreach (Sfx s in Enum.GetValues(typeof(Sfx))) if (lib.Get(s) == null) missing.Add(s.ToString());
            foreach (Music m in new[] { Music.Menu, Music.Gameplay, Music.Victory }) if (lib.Get(m) == null) missing.Add(m.ToString());
            if (lib.droneHum == null) missing.Add("droneHum");
            Add("All audio events have clips", missing.Count == 0, missing.Count > 0 ? "missing: " + string.Join(",", missing) : "");
            Add("Music is playing", AudioManager.Instance.CurrentMusic != Music.None, AudioManager.Instance.CurrentMusic.ToString());
        }

        // ------------------------------------------------------------------ helpers
        IEnumerator WaitForLevel(int n)
        {
            float t = 0f;
            while (t < 15f)
            {
                var gm = GameManager.Instance;
                var lm = LevelManager.Instance;
                if (gm != null && !gm.IsTransitioning && lm != null && lm.levelNumber == n) break;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
        }

        IEnumerator WaitForScene(string scene, float timeout)
        {
            float t = 0f;
            while (t < timeout)
            {
                var gm = GameManager.Instance;
                if (SceneManager.GetActiveScene().name == scene && (gm == null || !gm.IsTransitioning)) break;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = null;
            try
            {
                tex = ScreenCapture.CaptureScreenshotAsTexture();
                string file = Path.Combine(outputDir, "screenshots", name + ".png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                screenshots.Add("screenshots/" + name + ".png");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AutoTest] screenshot failed: " + e.Message);
            }
            finally
            {
                if (tex != null) Destroy(tex);
            }
        }

        void WriteReport()
        {
            int pass = 0, fail = 0;
            foreach (var r in records) if (r.passed) pass++; else fail++;
            var md = new StringBuilder();
            md.AppendLine("# EscapeCode automated build test report");
            md.AppendLine();
            md.AppendLine($"- Started (UTC): {started:yyyy-MM-dd HH:mm:ss}");
            md.AppendLine($"- Unity: {Application.unityVersion}, platform: {Application.platform}");
            md.AppendLine($"- Resolution: {Screen.width}x{Screen.height}");
            md.AppendLine($"- Result: **{pass} passed, {fail} failed**");
            md.AppendLine($"- Console errors/exceptions during the run: {consoleErrors}");
            md.AppendLine();
            md.AppendLine("| # | Check | Result | Details |");
            md.AppendLine("|---|-------|--------|---------|");
            for (int i = 0; i < records.Count; i++)
                md.AppendLine($"| {i + 1} | {records[i].name} | {(records[i].passed ? "PASS" : "FAIL")} | {records[i].details.Replace("|", "/")} |");
            if (errorSamples.Count > 0)
            {
                md.AppendLine();
                md.AppendLine("## Console error samples");
                foreach (var e in errorSamples) md.AppendLine("- " + e.Replace("\n", " "));
            }
            md.AppendLine();
            md.AppendLine("## Screenshots");
            foreach (var s in screenshots) md.AppendLine($"- {s}");
            File.WriteAllText(Path.Combine(outputDir, "autotest_report.md"), md.ToString());

            var json = new JsonReport
            {
                startedUtc = started.ToString("o"),
                unityVersion = Application.unityVersion,
                resolution = $"{Screen.width}x{Screen.height}",
                passed = pass,
                failed = fail,
                consoleErrors = consoleErrors,
                screenshots = screenshots,
                errorSamples = errorSamples
            };
            foreach (var r in records) json.results.Add(new JsonRecord { name = r.name, passed = r.passed, details = r.details });
            File.WriteAllText(Path.Combine(outputDir, "autotest_report.json"), JsonUtility.ToJson(json, true));
            Debug.Log($"[AutoTest] finished: {pass} passed, {fail} failed. Report: {outputDir}");
        }
    }
}
