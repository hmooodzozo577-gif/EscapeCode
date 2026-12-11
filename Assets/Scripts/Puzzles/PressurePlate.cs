using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Floor plate activated by a crate resting exactly on its tile. Plays the press / release animation,
    /// the activation ring effect and a sound. Deactivates when the crate leaves unless <see cref="latched"/>.
    /// Gates read <see cref="IsActive"/> as an unlock condition.
    /// </summary>
    public class PressurePlate : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public Sprite inactiveSprite;
        public Sprite activeSprite;
        public Sprite[] pressFrames;
        public Sprite[] releaseFrames;
        public float frameRate = 12f;
        public SpriteRenderer glow;
        [Tooltip("Stay active once triggered, even if the crate is pushed away.")]
        public bool latched;

        public bool IsActive { get; private set; }
        public Vector2Int Cell { get; private set; }

        public event System.Action<PressurePlate, bool> Changed;
        public static event System.Action<PressurePlate> AnyActivated;

        Sprite[] playing;
        float playTime;

        void Awake()
        {
            Cell = GridUtil.WorldToCell(transform.position);
            ApplyVisual();
        }

        void FixedUpdate()
        {
            if (latched && IsActive) return;
            bool occupied = PushableCrate.SettledAt(Cell);
            if (occupied != IsActive) SetActive(occupied);
        }

        void Update()
        {
            if (playing == null || spriteRenderer == null) return;
            playTime += Time.deltaTime;
            int i = (int)(playTime * frameRate);
            if (i >= playing.Length)
            {
                playing = null;
                ApplyVisual();
                return;
            }
            spriteRenderer.sprite = playing[i];
        }

        void SetActive(bool on)
        {
            IsActive = on;
            playing = on ? pressFrames : releaseFrames;
            playTime = 0f;
            if (playing == null || playing.Length == 0)
            {
                playing = null;
                ApplyVisual();
            }
            if (glow != null) glow.enabled = on;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(on ? Sfx.PlateOn : Sfx.PlateOff);
            if (on)
            {
                var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
                if (config != null) FxAnimation.Play(config.fx.plateActivation, 12f, transform.position, SortOrder.Effects);
            }
            Changed?.Invoke(this, on);
            if (on) AnyActivated?.Invoke(this);
        }

        void ApplyVisual()
        {
            if (spriteRenderer != null) spriteRenderer.sprite = IsActive ? activeSprite : inactiveSprite;
            if (glow != null) glow.enabled = IsActive;
        }
    }
}
