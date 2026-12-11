using System;
using UnityEngine;

namespace EscapeCode
{
    public enum LevelState
    {
        Intro,
        Playing,
        Paused,
        Failed,
        Completed
    }

    public enum FailReason
    {
        Drone,
        Time
    }

    public enum HintTrigger
    {
        Start,
        FirstMove,
        FirstPush,
        ChipCollected,
        AllChips,
        PlateActivated,
        GateOpened,
        TimerWarning,
        Delay
    }

    [Serializable]
    public class LevelHint
    {
        public HintTrigger trigger;
        public float delay;
        public string key;
        [NonSerialized] public bool shown;
    }

    /// <summary>
    /// Per-level game flow: intro card -> playing -> paused / failed / completed. Handles Escape (pause),
    /// R (restart), contextual tutorial hints, failure and completion, and saves progression.
    /// Restart reloads the scene, which resets the player, crates, plates, chips, gates, drones and timer.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        public int levelNumber = 1;
        public string titleKey;
        public string introKey;
        public bool isFinalLevel;
        public TextAsset mapAsset;

        [Header("References")]
        public PlayerMovement player;
        public ObjectiveManager objectives;
        public CountdownTimer timer;
        public SecurityGate[] gates = new SecurityGate[0];
        public GameplayUI ui;
        public CameraFitter cameraFitter;
        public LevelHint[] hints = new LevelHint[0];

        public LevelState State { get; private set; } = LevelState.Intro;
        public bool IsPlaying => State == LevelState.Playing;
        public FailReason LastFailReason { get; private set; }
        public float PlayTime { get; private set; }

        public event Action<LevelState> StateChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        void Start()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(Music.Gameplay);
            Subscribe();
            if (ui != null) ui.Bind(this);
            if (player != null) player.ControlsEnabled = false;

            bool autoTest = GameManager.Instance != null && GameManager.Instance.AutoTestActive;
            if (GameManager.SkipNextIntro)
            {
                GameManager.SkipNextIntro = false;
                BeginPlay();
            }
            else
            {
                SetState(LevelState.Intro);
                if (ui != null) ui.ShowIntro(levelNumber, titleKey, introKey);
            }
            if (autoTest && State == LevelState.Intro) { /* the QA runner decides when to start */ }
        }

        void Subscribe()
        {
            if (objectives != null)
            {
                objectives.Changed += OnObjectivesChanged;
            }
            ObjectiveManager.ChipCollected += OnChipCollected;
            PressurePlate.AnyActivated += OnPlateActivated;
            SecurityGate.Opened += OnGateOpened;
            PushableCrate.Pushed += OnCratePushed;
            PlayerMovement.FirstMove += OnFirstMove;
            if (timer != null)
            {
                timer.Expired += OnTimerExpired;
                timer.Warning += OnTimerWarning;
            }
        }

        void Unsubscribe()
        {
            if (objectives != null) objectives.Changed -= OnObjectivesChanged;
            ObjectiveManager.ChipCollected -= OnChipCollected;
            PressurePlate.AnyActivated -= OnPlateActivated;
            SecurityGate.Opened -= OnGateOpened;
            PushableCrate.Pushed -= OnCratePushed;
            PlayerMovement.FirstMove -= OnFirstMove;
            if (timer != null)
            {
                timer.Expired -= OnTimerExpired;
                timer.Warning -= OnTimerWarning;
            }
        }

        void SetState(LevelState s)
        {
            State = s;
            StateChanged?.Invoke(s);
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            if (GameManager.Instance != null && GameManager.Instance.IsTransitioning) return;
            bool autoTest = GameManager.Instance != null && GameManager.Instance.AutoTestActive;

            switch (State)
            {
                case LevelState.Intro:
                    if (!autoTest && (input.AnyKeyPressed || input.ConfirmPressed)) BeginPlay();
                    break;
                case LevelState.Playing:
                    PlayTime += Time.deltaTime;
                    if (input.PausePressed) Pause();
                    else if (input.RestartPressed) Restart();
                    UpdateDelayedHints();
                    break;
                case LevelState.Paused:
                    if (input.PausePressed && ui != null) ui.HandlePauseCancel();
                    else if (input.RestartPressed && ui != null && ui.IsPauseRootOpen) Restart();
                    break;
                case LevelState.Failed:
                    if (input.RestartPressed) Restart();
                    break;
            }
        }

        // ------------------------------------------------------------------ flow
        public void BeginPlay()
        {
            if (State == LevelState.Playing) return;
            SetState(LevelState.Playing);
            if (ui != null) ui.HideIntro();
            if (player != null) player.ControlsEnabled = true;
            if (timer != null) timer.Running = true;
            FireHint(HintTrigger.Start);
        }

        public void Pause()
        {
            if (State != LevelState.Playing) return;
            SetState(LevelState.Paused);
            Time.timeScale = 0f;
            if (player != null) player.ControlsEnabled = false;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Pause);
            if (ui != null) ui.ShowPause();
        }

        public void Resume()
        {
            if (State != LevelState.Paused) return;
            Time.timeScale = 1f;
            SetState(LevelState.Playing);
            if (player != null) player.ControlsEnabled = true;
            if (ui != null) ui.HidePause();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        public void Fail(FailReason reason)
        {
            if (State != LevelState.Playing) return;
            LastFailReason = reason;
            SetState(LevelState.Failed);
            if (player != null) player.Stop();
            if (timer != null) timer.Running = false;
            var audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.Play(reason == FailReason.Drone ? Sfx.DroneAlert : Sfx.TimerWarning);
                audio.Play(Sfx.Failure, 0.9f);
            }
            if (cameraFitter != null) cameraFitter.Shake();
            if (player != null)
            {
                SimpleBurst.Spawn(player.transform.position, GameColors.Red, 14, 2.5f);
                var anim = player.GetComponent<PlayerAnimation>();
                if (anim != null) anim.PlayOneShot(anim.damage, 12f, true);
            }
            if (ui != null) ui.ShowFailure(reason);
        }

        public void CompleteLevel()
        {
            if (State != LevelState.Playing) return;
            SetState(LevelState.Completed);
            if (player != null) player.Stop();
            if (timer != null) timer.Running = false;
            SaveManager.MarkCompleted(levelNumber);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.LevelComplete);
            if (player != null)
            {
                SimpleBurst.Spawn(player.transform.position, GameColors.Cyan, 22, 3.5f, 0.8f);
                var anim = player.GetComponent<PlayerAnimation>();
                if (anim != null) anim.PlayOneShot(anim.victory, 10f, true);
            }
            if (ui != null) ui.ShowComplete(levelNumber, isFinalLevel);
        }

        public void GoToNext()
        {
            if (GameManager.Instance == null) return;
            if (isFinalLevel) GameManager.Instance.LoadVictory();
            else GameManager.Instance.LoadLevel(levelNumber + 1);
        }

        public void Replay()
        {
            GameManager.SkipNextIntro = false;
            if (GameManager.Instance != null) GameManager.Instance.LoadLevel(levelNumber);
        }

        // ------------------------------------------------------------------ events -> hints
        void OnObjectivesChanged()
        {
            if (ui != null) ui.RefreshObjective();
        }

        void OnChipCollected(int collected, int required)
        {
            FireHint(HintTrigger.ChipCollected);
            if (collected >= required) FireHint(HintTrigger.AllChips);
        }

        void OnPlateActivated(PressurePlate plate) => FireHint(HintTrigger.PlateActivated);

        void OnGateOpened(SecurityGate gate)
        {
            FireHint(HintTrigger.GateOpened);
            if (ui != null) ui.RefreshObjective();
        }

        void OnCratePushed(PushableCrate crate) => FireHint(HintTrigger.FirstPush);
        void OnFirstMove() => FireHint(HintTrigger.FirstMove);

        void OnTimerWarning() => FireHint(HintTrigger.TimerWarning);

        void OnTimerExpired()
        {
            if (State == LevelState.Playing) Fail(FailReason.Time);
        }

        void FireHint(HintTrigger trigger)
        {
            if (hints == null || ui == null) return;
            foreach (var h in hints)
            {
                if (h.shown || h.trigger != trigger) continue;
                h.shown = true;
                ui.ShowHint(h.key);
            }
        }

        void UpdateDelayedHints()
        {
            if (hints == null || ui == null) return;
            foreach (var h in hints)
            {
                if (h.shown || h.trigger != HintTrigger.Delay || PlayTime < h.delay) continue;
                h.shown = true;
                bool gatesOpen = true;
                foreach (var g in gates) if (g != null && !g.IsOpen) gatesOpen = false;
                if (!gatesOpen) ui.ShowHint(h.key);
            }
        }
    }
}
