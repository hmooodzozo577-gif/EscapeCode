using System.Collections.Generic;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Solid metal crate that moves exactly one tile per push (grid-aligned, kinematic, deterministic).
    /// A push is refused when the destination holds a wall, prop, closed gate, another crate, or a
    /// crate-blocking volume (uncollected chip, gate doorway, exit).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PushableCrate : MonoBehaviour
    {
        public static readonly List<PushableCrate> All = new List<PushableCrate>();
        public static event System.Action<PushableCrate> Pushed;

        public float moveDuration = 0.16f;
        [Header("Visuals (optional)")]
        public SpriteRenderer spriteRenderer;
        public Sprite idleSprite;
        public Sprite[] pushFrames;

        public Vector2Int Cell { get; private set; }
        public Vector2Int StartCell { get; private set; }
        public bool IsMoving { get; private set; }

        Rigidbody2D body;
        Vector2 from, to;
        float progress;
        static readonly List<Collider2D> Buffer = new List<Collider2D>(8);

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Cell = GridUtil.WorldToCell(transform.position);
            StartCell = Cell;
            Vector2 center = GridUtil.CellCenter(Cell);
            transform.position = center;
            body.position = center;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool CanMoveTo(Vector2Int target)
        {
            foreach (var other in All)
                if (other != this && other.Cell == target) return false;

            Vector2 center = GridUtil.CellCenter(target);
            var solid = new ContactFilter2D { useTriggers = false };
            solid.SetLayerMask(Layers.CrateSolidMask);
            Buffer.Clear();
            Physics2D.OverlapBox(center, Vector2.one * 0.8f, 0f, solid, Buffer);
            foreach (var c in Buffer)
                if (c != null && c.attachedRigidbody != body) return false;

            var blockers = new ContactFilter2D { useTriggers = true };
            blockers.SetLayerMask(Layers.CrateTriggerMask);
            Buffer.Clear();
            Physics2D.OverlapBox(center, Vector2.one * 0.8f, 0f, blockers, Buffer);
            foreach (var c in Buffer)
                if (c != null && c.gameObject.activeInHierarchy) return false;
            return true;
        }

        public bool TryPush(Vector2Int direction)
        {
            if (IsMoving) return false;
            var target = Cell + direction;
            if (!CanMoveTo(target)) return false;
            Cell = target;
            from = body.position;
            to = GridUtil.CellCenter(target);
            progress = 0f;
            IsMoving = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.CratePush, 0.8f, 0.08f);
            Pushed?.Invoke(this);
            return true;
        }

        void FixedUpdate()
        {
            if (!IsMoving) return;
            progress += Time.fixedDeltaTime / Mathf.Max(0.01f, moveDuration);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
            body.MovePosition(Vector2.Lerp(from, to, k));
            if (spriteRenderer != null && pushFrames != null && pushFrames.Length > 0)
                spriteRenderer.sprite = pushFrames[Mathf.Min(pushFrames.Length - 1, (int)(Mathf.Clamp01(progress) * pushFrames.Length))];
            if (progress >= 1f)
            {
                body.MovePosition(to);
                IsMoving = false;
                if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
            }
        }

        /// <summary>True when a crate has finished moving onto <paramref name="cell"/>.</summary>
        public static bool SettledAt(Vector2Int cell)
        {
            foreach (var crate in All)
                if (crate.Cell == cell && !crate.IsMoving) return true;
            return false;
        }

        public static PushableCrate At(Vector2Int cell)
        {
            foreach (var crate in All)
                if (crate.Cell == cell) return crate;
            return null;
        }
    }
}
