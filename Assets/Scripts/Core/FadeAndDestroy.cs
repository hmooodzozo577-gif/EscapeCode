using UnityEngine;

namespace EscapeCode
{
    /// <summary>Fades a SpriteRenderer to transparent and destroys the object.</summary>
    public class FadeAndDestroy : MonoBehaviour
    {
        public float duration = 0.4f;
        SpriteRenderer spriteRenderer;
        float t;
        float startAlpha;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            startAlpha = spriteRenderer != null ? spriteRenderer.color.a : 1f;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (spriteRenderer != null)
            {
                var c = spriteRenderer.color;
                c.a = startAlpha * (1f - t / duration);
                spriteRenderer.color = c;
            }
            if (t >= duration) Destroy(gameObject);
        }
    }
}
