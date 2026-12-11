using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>Pulses the alpha (and optionally scale) of a SpriteRenderer, UI Graphic or CanvasGroup.</summary>
    public class Pulse : MonoBehaviour
    {
        public float minAlpha = 0.4f;
        public float maxAlpha = 1f;
        public float frequency = 1f;
        public float scaleAmount;
        public bool unscaledTime = true;

        SpriteRenderer spriteRenderer;
        Graphic graphic;
        CanvasGroup group;
        Vector3 baseScale;
        float phase;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            graphic = GetComponent<Graphic>();
            group = GetComponent<CanvasGroup>();
            baseScale = transform.localScale;
            phase = Random.value * 6f;
        }

        void Update()
        {
            float t = unscaledTime ? Time.unscaledTime : Time.time;
            float k = 0.5f + 0.5f * Mathf.Sin((t * frequency + phase) * Mathf.PI * 2f);
            float a = Mathf.Lerp(minAlpha, maxAlpha, k);
            if (spriteRenderer != null) { var c = spriteRenderer.color; c.a = a; spriteRenderer.color = c; }
            if (graphic != null) { var c = graphic.color; c.a = a; graphic.color = c; }
            if (group != null) group.alpha = a;
            if (scaleAmount != 0f) transform.localScale = baseScale * (1f + scaleAmount * k);
        }
    }
}
