using UnityEngine;

namespace EscapeCode
{
    /// <summary>Tiny sprite particle burst (chip pickup, gate unlock, escape) - no ParticleSystem setup needed.</summary>
    public class SimpleBurst : MonoBehaviour
    {
        struct Particle
        {
            public Transform T;
            public SpriteRenderer R;
            public Vector2 Velocity;
        }

        Particle[] particles;
        float life;
        float duration;
        Color color;

        public static void Spawn(Vector2 position, Color color, int count = 14, float speed = 3f, float duration = 0.6f)
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            var sprite = config != null ? config.particleSprite : null;
            if (sprite == null) return;
            var go = new GameObject("Burst");
            go.transform.position = position;
            var burst = go.AddComponent<SimpleBurst>();
            burst.color = color;
            burst.duration = duration;
            burst.particles = new Particle[count];
            for (int i = 0; i < count; i++)
            {
                var p = new GameObject("p");
                p.transform.SetParent(go.transform, false);
                var r = p.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.color = color;
                r.sortingOrder = SortOrder.Effects;
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                var v = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.6f, 1.2f);
                p.transform.localScale = Vector3.one * Random.Range(0.6f, 1.2f);
                burst.particles[i] = new Particle { T = p.transform, R = r, Velocity = v };
            }
            if (config.glowSprite != null)
            {
                var glow = new GameObject("flash").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(go.transform, false);
                glow.sprite = config.glowSprite;
                glow.color = new Color(color.r, color.g, color.b, 0.6f);
                glow.sortingOrder = SortOrder.Effects - 1;
                glow.transform.localScale = Vector3.one * 2.5f;
                glow.gameObject.AddComponent<FadeAndDestroy>().duration = duration * 0.7f;
            }
        }

        void Update()
        {
            life += Time.deltaTime;
            float k = Mathf.Clamp01(life / duration);
            for (int i = 0; i < particles.Length; i++)
            {
                ref var p = ref particles[i];
                p.Velocity *= 1f - Time.deltaTime * 3f;
                p.T.localPosition += (Vector3)(p.Velocity * Time.deltaTime);
                var c = color;
                c.a = 1f - k;
                p.R.color = c;
            }
            if (life >= duration) Destroy(gameObject);
        }
    }
}
