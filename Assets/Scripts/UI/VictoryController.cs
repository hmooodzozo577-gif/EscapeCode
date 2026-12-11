using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>
    /// Final victory sequence (design package "Final victory" screen): the solved Level 5 room with ECHO in the
    /// open final gate, the final-escape effect plays at the gate while the scene dims to 72%, then ECHO's
    /// victory animation appears beside the localized ending panel (Replay Game / Level Select / Main Menu).
    /// Any key skips the intro.
    /// </summary>
    public class VictoryController : MonoBehaviour
    {
        public CanvasGroup dim;
        [Range(0f, 1f)] public float dimAlpha = 0.72f;
        public Image escapeFx;
        public Sprite[] escapeFrames;
        public float escapeFps = 10f;
        public GameObject celebration;
        public Image echoImage;
        public Sprite[] victoryFrames;
        public Image echoFx;
        public float victoryFps = 10f;

        public UIPanel panel;
        public Button replayButton;
        public Button levelSelectButton;
        public Button menuButton;

        bool skip;
        bool finished;

        void Awake()
        {
            if (replayButton != null) replayButton.onClick.AddListener(() => GameManager.Instance.LoadLevel(1));
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(() => GameManager.Instance.LoadMainMenu(true));
            if (menuButton != null) menuButton.onClick.AddListener(() => GameManager.Instance.LoadMainMenu());
        }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            if (panel != null) panel.Hide(true);
            if (celebration != null) celebration.SetActive(false);
            if (dim != null) dim.alpha = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMusic(Music.None, 0.3f);
                AudioManager.Instance.Play(Sfx.Victory);
            }
            yield return Wait(0.5f);
            float t = 0f;
            float duration = escapeFrames != null && escapeFrames.Length > 0 ? escapeFrames.Length / escapeFps : 0.8f;
            if (escapeFx != null) escapeFx.enabled = true;
            while (t < duration + 0.6f && !skip)
            {
                t += Time.deltaTime;
                if (escapeFx != null && escapeFrames != null && escapeFrames.Length > 0)
                {
                    int i = Mathf.Min(escapeFrames.Length - 1, (int)(t * escapeFps));
                    escapeFx.sprite = escapeFrames[i];
                }
                if (dim != null) dim.alpha = Mathf.Lerp(0f, dimAlpha, t / (duration + 0.6f));
                yield return null;
            }
            if (dim != null) dim.alpha = dimAlpha;
            if (escapeFx != null) escapeFx.enabled = false;
            finished = true;
            if (celebration != null) celebration.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(Music.Victory, 1.5f);
            if (panel != null)
            {
                panel.onCancel = () => GameManager.Instance.LoadMainMenu();
                panel.Show();
            }
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !skip)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (!finished && input != null && input.AnyKeyPressed) skip = true;
            if (finished)
            {
                SetFrame(echoImage, victoryFrames, Time.time * victoryFps);
                SetFrame(echoFx, escapeFrames, Time.time * escapeFps);
            }
            if (finished && input != null && input.PausePressed && panel != null && UIPanel.Top == panel)
                panel.onCancel?.Invoke();
        }

        static void SetFrame(Image image, Sprite[] frames, float time)
        {
            if (image == null || frames == null || frames.Length == 0) return;
            image.sprite = frames[(int)time % frames.Length];
        }
    }
}
