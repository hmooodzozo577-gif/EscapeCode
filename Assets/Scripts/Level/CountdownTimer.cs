using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Level countdown (Level 4: 25 seconds, set by the level map's @timer). Runs on scaled time so pausing freezes it.
    /// Warning (design: yellow + "15 seconds left!") at 15 s, critical (red pulse + beep every second) at 10 s,
    /// danger vignette at 5 s, and <see cref="Expired"/> at zero.
    /// </summary>
    public class CountdownTimer : MonoBehaviour
    {
        public float duration = 25f;
        public float warningThreshold = 15f;
        public float criticalThreshold = 10f;
        public float dangerThreshold = 5f;

        public float Remaining { get; private set; }
        public bool Running { get; set; }
        public bool InWarning => Remaining <= warningThreshold;
        public bool InCritical => Remaining <= criticalThreshold;
        public bool InDanger => Remaining <= dangerThreshold;

        public event System.Action<float> Tick;
        public event System.Action Warning;
        public event System.Action Expired;

        bool warned;
        int lastWholeSecond = -1;

        void Awake() => ResetTimer();

        public void ResetTimer()
        {
            Remaining = duration;
            warned = false;
            lastWholeSecond = Mathf.CeilToInt(duration);
            Running = false;
        }

        /// <summary>QA / tests: jump the countdown.</summary>
        public void SetRemaining(float seconds) => Remaining = Mathf.Max(0f, seconds);

        void Update()
        {
            if (!Running) return;
            Remaining -= Time.deltaTime;
            if (!warned && Remaining <= warningThreshold)
            {
                warned = true;
                Warning?.Invoke();
            }
            int whole = Mathf.CeilToInt(Mathf.Max(0f, Remaining));
            if (whole != lastWholeSecond)
            {
                lastWholeSecond = whole;
                if (InCritical && whole > 0 && AudioManager.Instance != null)
                    AudioManager.Instance.Play(Sfx.TimerWarning, 0.8f);
            }
            if (Remaining <= 0f)
            {
                Remaining = 0f;
                Running = false;
                Tick?.Invoke(0f);
                Expired?.Invoke();
                return;
            }
            Tick?.Invoke(Remaining);
        }
    }
}
