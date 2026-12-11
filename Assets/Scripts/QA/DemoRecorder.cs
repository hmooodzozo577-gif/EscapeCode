using System;
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Records a complete playthrough for the gameplay video:
    /// <c>EscapeCode.exe -recordDemo DIR [-demoFps 30] -screen-fullscreen 1 -screen-width 1920 -screen-height 1080</c>.
    /// Game time advances exactly 1/fps per frame (<see cref="Time.captureFramerate"/>). Every frame is written to
    /// DIR/frames as JPG, and the mixed game audio to DIR/audio.wav (<see cref="AudioRenderer"/>). The video therefore
    /// plays at true speed with sound, however slowly the frames are saved. Encode it with ffmpeg afterwards.
    /// The run plays: main menu → story → Levels 1–5 (QA autopilot) → victory → level select → Arabic menu.
    /// It uses its own save profile, so the player's progress is never touched. Never active in normal play.
    /// </summary>
    public class DemoRecorder : MonoBehaviour
    {
        const string DemoSaveFile = "escapecode_demo_save.json";

        string dir;
        string framesDir;
        int fps = 30;
        int frame;
        bool recording;
        bool audioOk;
        int channels;
        int sampleRate;
        long audioFrames;
        FileStream wav;
        BinaryWriter wavWriter;
        NativeArray<float> buffer;
        StreamWriter log;

        void Awake()
        {
            dir = ArgValue("-recordDemo");
            if (string.IsNullOrEmpty(dir) || dir.StartsWith("-")) dir = Path.Combine(Application.persistentDataPath, "demo");
            if (int.TryParse(ArgValue("-demoFps"), out int f) && f > 0) fps = f;
            framesDir = Path.Combine(dir, "frames");
            Directory.CreateDirectory(framesDir);
            log = new StreamWriter(Path.Combine(dir, "demo_log.txt")) { AutoFlush = true };
            SaveManager.UseProfile(DemoSaveFile, true);
            LocalizationManager.SetLanguage(Language.English, false);
            Time.captureFramerate = fps;
            Log($"demo start, fps={fps}, screen={Screen.width}x{Screen.height}");
        }

        static string ArgValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        void Log(string message)
        {
            Debug.Log("[Demo] " + message);
            log?.WriteLine($"{frame / (float)fps,7:0.00}s  {message}");
        }

        IEnumerator Start()
        {
            StartCoroutine(Capture());
            yield return Script();
            yield return Hold(1.2f);
            Finish();
            yield return null;
            Application.Quit();
        }

        // ------------------------------------------------------------------ the playthrough
        IEnumerator Script()
        {
            yield return WaitForScene(SceneNames.MainMenu);
            var menu = FindAnyObjectByType<MainMenuController>();
            yield return Hold(3.5f);
            Log("main menu → Play");
            yield return Press(menu.playButton);           // fresh save: the story card
            yield return Hold(6.0f);
            Log("story → Begin");
            yield return Press(menu.storyBeginButton);

            for (int n = 1; n <= SaveData.LevelCount; n++)
            {
                yield return WaitForLevel(n, null);
                var level = LevelManager.Instance;
                yield return Hold(3.2f);                    // the level intro card
                level.BeginPlay();
                yield return Hold(1.0f);
                bool completed = false;
                for (int attempt = 1; attempt <= 3 && !completed; attempt++)
                {
                    var result = new AutoPilotResult();
                    yield return AutoPilot.Play(level, result);
                    completed = result.Completed;
                    Log($"level {n} attempt {attempt}: completed={result.Completed} failed={result.Failed} " +
                        $"reason={result.FailReason} steps={result.Steps}/{result.PlannedSteps} time={result.Duration:0.0}s {result.Error}");
                    if (!completed)
                    {
                        yield return Hold(2.5f);            // the failure screen stays readable
                        var old = level;
                        yield return Press(level.ui.retryButton);
                        yield return WaitForLevel(n, old);
                        level = LevelManager.Instance;
                        yield return Hold(0.6f);
                        if (level.State == LevelState.Intro) level.BeginPlay();
                    }
                }
                yield return Hold(3.2f);                    // the level complete card
                Log($"level {n} → next");
                yield return Press(level.ui.nextButton);    // Level 5: "Escape!" → victory
            }

            yield return WaitForScene(SceneNames.Victory);
            yield return Hold(10.0f);
            var victory = FindAnyObjectByType<VictoryController>();
            Log("victory → level select");
            yield return Press(victory.levelSelectButton);
            yield return WaitForScene(SceneNames.MainMenu);
            yield return Hold(3.5f);                        // every level completed

            menu = FindAnyObjectByType<MainMenuController>();
            menu.levelSelect.Back();
            yield return Hold(1.0f);
            Log("language → Arabic");
            yield return Press(menu.languageButton);
            yield return Hold(3.5f);
            yield return Press(menu.levelSelectButton);
            yield return Hold(3.5f);
        }

        /// <summary>Waits a number of seconds of video time (frames, not real time).</summary>
        IEnumerator Hold(float seconds)
        {
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * fps));
            for (int i = 0; i < frames; i++) yield return null;
        }

        IEnumerator Press(Button button)
        {
            if (button == null) yield break;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
            yield return Hold(0.6f);
            button.onClick.Invoke();
        }

        IEnumerator WaitForScene(string scene)
        {
            int guard = fps * 30;
            while ((SceneManager.GetActiveScene().name != scene || GameManager.Instance.IsTransitioning) && guard-- > 0)
                yield return null;
            yield return Hold(0.2f);
        }

        IEnumerator WaitForLevel(int number, LevelManager previous)
        {
            int guard = fps * 30;
            while ((LevelManager.Instance == null || LevelManager.Instance == previous || LevelManager.Instance.levelNumber != number
                    || GameManager.Instance.IsTransitioning) && guard-- > 0)
                yield return null;
            yield return Hold(0.2f);
        }

        // ------------------------------------------------------------------ capture
        IEnumerator Capture()
        {
            yield return null;
            sampleRate = AudioSettings.outputSampleRate;
            channels = SpeakerChannels(AudioSettings.speakerMode);
            audioOk = AudioRenderer.Start();
            if (audioOk) OpenWav();
            Log($"audio renderer started={audioOk}, {sampleRate} Hz, {channels} ch");
            recording = true;
            var endOfFrame = new WaitForEndOfFrame();
            while (recording)
            {
                yield return endOfFrame;
                if (!recording) break;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(framesDir, $"f{frame:000000}.jpg"), tex.EncodeToJPG(93));
                Destroy(tex);
                if (audioOk) RenderAudio();
                frame++;
            }
        }

        static int SpeakerChannels(AudioSpeakerMode mode)
        {
            switch (mode)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                default: return 2;
            }
        }

        void RenderAudio()
        {
            int samples = AudioRenderer.GetSampleCountForCaptureFrame();
            if (samples <= 0) return;
            int length = samples * channels;
            if (!buffer.IsCreated || buffer.Length != length)
            {
                if (buffer.IsCreated) buffer.Dispose();
                buffer = new NativeArray<float>(length, Allocator.Persistent);
            }
            if (!AudioRenderer.Render(buffer)) return;
            for (int i = 0; i < length; i++)
                wavWriter.Write((short)Mathf.Clamp(Mathf.RoundToInt(buffer[i] * 32767f), -32768, 32767));
            audioFrames += samples;
        }

        void OpenWav()
        {
            wav = new FileStream(Path.Combine(dir, "audio.wav"), FileMode.Create, FileAccess.Write);
            wavWriter = new BinaryWriter(wav);
            WriteWavHeader(0);
        }

        void WriteWavHeader(long dataBytes)
        {
            wavWriter.Seek(0, SeekOrigin.Begin);
            wavWriter.Write(new[] { 'R', 'I', 'F', 'F' });
            wavWriter.Write((int)(36 + dataBytes));
            wavWriter.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            wavWriter.Write(16);
            wavWriter.Write((short)1);
            wavWriter.Write((short)channels);
            wavWriter.Write(sampleRate);
            wavWriter.Write(sampleRate * channels * 2);
            wavWriter.Write((short)(channels * 2));
            wavWriter.Write((short)16);
            wavWriter.Write(new[] { 'd', 'a', 't', 'a' });
            wavWriter.Write((int)dataBytes);
        }

        void Finish()
        {
            recording = false;
            if (audioOk)
            {
                AudioRenderer.Stop();
                WriteWavHeader(audioFrames * channels * 2);
                wavWriter.Flush();
                wav.Dispose();
            }
            if (buffer.IsCreated) buffer.Dispose();
            Time.captureFramerate = 0;
            Log($"demo end: {frame} frames ({frame / (float)fps:0.0}s), audio {audioFrames / (float)Mathf.Max(1, sampleRate):0.0}s");
            File.WriteAllText(Path.Combine(dir, "demo_info.txt"),
                $"fps={fps}\nframes={frame}\naudio={(audioOk ? "audio.wav" : "none")}\nsampleRate={sampleRate}\nchannels={channels}\n");
            log?.Dispose();
            SaveManager.UseProfile(SaveManager.DefaultFileName, false);
            try { File.Delete(Path.Combine(Application.persistentDataPath, DemoSaveFile)); } catch { /* ignore */ }
        }
    }
}
