using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>Plays a sprite sequence on a SpriteRenderer or UI Image.</summary>
    public class SpriteAnimator : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 6f;
        public bool unscaledTime;
        public bool randomStart = true;

        SpriteRenderer spriteRenderer;
        Image image;
        float time;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            image = GetComponent<Image>();
            if (randomStart) time = Random.value * 10f;
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            var sprite = frames[(int)(time * fps) % frames.Length];
            if (spriteRenderer != null) spriteRenderer.sprite = sprite;
            if (image != null) image.sprite = sprite;
        }
    }
}
