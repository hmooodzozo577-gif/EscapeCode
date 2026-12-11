using System.Collections.Generic;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Two-by-two security door in the top wall. Locked (red, solid) until all its conditions are met -
    /// required chips collected and every linked pressure plate active - then it plays the opening animation,
    /// shows the exit glow and stops blocking. The final gate (Level 5) shows one lamp per satisfied condition
    /// while locked. If a condition is lost it plays the closing animation once the doorway is clear.
    /// </summary>
    public class SecurityGate : MonoBehaviour
    {
        public ObjectiveManager objectives;
        public bool requireChips = true;
        public PressurePlate[] plates = new PressurePlate[0];

        [Header("Visuals")]
        public SpriteRenderer doorRenderer;
        public Sprite lockedSprite;
        public Sprite openSprite;
        public Sprite[] openingFrames;
        public Sprite[] closingFrames;
        [Tooltip("Final gate only: lamp frames for 0..N satisfied conditions while locked.")]
        public Sprite[] finalLampFrames;
        public bool finalGate;
        public float frameRate = 12f;
        public SpriteRenderer statusGlow;
        public GameObject exitGlow;
        public BoxCollider2D blocker;

        public bool IsOpen { get; private set; }
        public static event System.Action<SecurityGate> Opened;

        Sprite[] playing;
        float playTime;
        static readonly List<Collider2D> DoorwayBuffer = new List<Collider2D>(4);

        public bool ConditionsMet
        {
            get
            {
                if (requireChips && objectives != null && !objectives.ChipsComplete) return false;
                foreach (var p in plates)
                    if (p != null && !p.IsActive) return false;
                return true;
            }
        }

        /// <summary>Number of satisfied conditions (each chip and each plate counts once).</summary>
        public int SatisfiedConditions
        {
            get
            {
                int n = 0;
                if (requireChips && objectives != null) n += Mathf.Min(objectives.CollectedChips, objectives.requiredChips);
                foreach (var p in plates) if (p != null && p.IsActive) n++;
                return n;
            }
        }

        void Start()
        {
            if (exitGlow != null) exitGlow.SetActive(false);
            ApplyStaticFrame();
            ApplyGlow();
        }

        void Update()
        {
            bool want = ConditionsMet;
            if (want && !IsOpen) Open();
            else if (!want && IsOpen && DoorwayClear()) Close();

            if (playing != null)
            {
                playTime += Time.deltaTime;
                int i = (int)(playTime * frameRate);
                if (i >= playing.Length) playing = null;
                else if (doorRenderer != null) doorRenderer.sprite = playing[i];
            }
            if (playing == null) ApplyStaticFrame();
        }

        void ApplyStaticFrame()
        {
            if (doorRenderer == null) return;
            if (IsOpen) { if (openSprite != null) doorRenderer.sprite = openSprite; return; }
            if (finalGate && finalLampFrames != null && finalLampFrames.Length > 0)
                doorRenderer.sprite = finalLampFrames[Mathf.Clamp(SatisfiedConditions, 0, finalLampFrames.Length - 1)];
            else if (lockedSprite != null)
                doorRenderer.sprite = lockedSprite;
        }

        void Open()
        {
            IsOpen = true;
            if (blocker != null) blocker.enabled = false;
            playing = openingFrames != null && openingFrames.Length > 0 ? openingFrames : null;
            playTime = 0f;
            if (exitGlow != null) exitGlow.SetActive(true);
            ApplyGlow();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.GateOpen);
            Opened?.Invoke(this);
        }

        void Close()
        {
            IsOpen = false;
            if (blocker != null) blocker.enabled = true;
            playing = closingFrames != null && closingFrames.Length > 0 ? closingFrames : null;
            playTime = 0f;
            if (exitGlow != null) exitGlow.SetActive(false);
            ApplyGlow();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.GateClose);
        }

        /// <summary>Instantly re-evaluates the gate (tests / QA).</summary>
        public void Refresh()
        {
            if (ConditionsMet && !IsOpen) Open();
        }

        bool DoorwayClear()
        {
            Vector2 size = blocker != null ? blocker.size * 0.95f : new Vector2(1.9f, 1.9f);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Layers.DoorwayOccupantMask);
            DoorwayBuffer.Clear();
            Vector2 center = blocker != null ? (Vector2)transform.TransformPoint(blocker.offset) : (Vector2)transform.position;
            return Physics2D.OverlapBox(center, size, 0f, filter, DoorwayBuffer) == 0;
        }

        void ApplyGlow()
        {
            if (statusGlow == null) return;
            var c = IsOpen ? GameColors.Cyan : GameColors.Red;
            c.a = 0.4f;
            statusGlow.color = c;
        }
    }
}
