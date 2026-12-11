using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Collectible electronic access chip. Collected when ECHO touches it: sound, collect animation and
    /// sparkle effect, ECHO's collect pose, registration with the level's <see cref="ObjectiveManager"/>,
    /// then it disappears. Its child "CrateBlocker" volume stops crates from being pushed on top of it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CodeChip : MonoBehaviour
    {
        public Color burstColor = new Color(1f, 0.82f, 0.25f);
        public bool decorative;

        public bool Collected { get; private set; }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (decorative || Collected || !other.CompareTag("Player")) return;
            var level = LevelManager.Instance;
            if (level != null && !level.IsPlaying) return;
            Collect();
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.ChipCollect);
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            if (config != null)
            {
                FxAnimation.Play(config.fx.chipCollect, 15f, transform.position, SortOrder.Effects);
                FxAnimation.Play(config.fx.chipSparkle, 12f, (Vector2)transform.position + new Vector2(0.3f, 0.35f), SortOrder.Effects + 1);
                FxAnimation.Play(config.fx.chipSparkle, 12f, (Vector2)transform.position + new Vector2(-0.35f, 0.1f), SortOrder.Effects + 1);
            }
            SimpleBurst.Spawn(transform.position, burstColor, 10, 2.5f, 0.5f);
            var level = LevelManager.Instance;
            if (level != null)
            {
                if (level.objectives != null) level.objectives.RegisterChip(this);
                var anim = level.player != null ? level.player.GetComponent<PlayerAnimation>() : null;
                if (anim != null) anim.PlayOneShot(anim.collect);
            }
            gameObject.SetActive(false);
        }
    }
}
