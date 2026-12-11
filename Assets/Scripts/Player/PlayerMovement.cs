using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Rigidbody2D top-down controller for ECHO. Four-directional, constant speed, no jumping.
    /// "Lane assist" gently centres the robot on the tile row/column it is travelling along so it slides
    /// into one-tile corridors and lines up with crates. Walking into a crate for a short moment pushes it
    /// exactly one tile (see <see cref="PushableCrate"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        public float speed = 4.5f;
        public float laneAssist = 14f;
        [Tooltip("Seconds of continuous pushing before a crate moves.")]
        public float pushDelay = 0.1f;
        public float footstepInterval = 0.3f;

        public bool ControlsEnabled { get; set; } = true;
        public Vector2Int Facing { get; private set; } = Vector2Int.down;
        public bool IsMoving { get; private set; }
        public Vector2Int Cell => GridUtil.WorldToCell(body.position);
        public Rigidbody2D Body => body;

        Rigidbody2D body;
        ContactFilter2D crateFilter;
        readonly System.Collections.Generic.List<RaycastHit2D> hits = new System.Collections.Generic.List<RaycastHit2D>(4);
        float pushTimer;
        float stepTimer;
        bool hasMoved;

        public static event System.Action FirstMove;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            crateFilter = new ContactFilter2D { useTriggers = false };
            crateFilter.SetLayerMask(1 << Layers.Crates);
        }

        void FixedUpdate()
        {
            Vector2Int dir = ControlsEnabled ? InputReader.CurrentMove : Vector2Int.zero;
            if (dir != Vector2Int.zero) Facing = dir;

            Vector2 velocity = (Vector2)dir * speed;
            Vector2 pos = body.position;
            if (dir.x != 0)
            {
                float lane = Mathf.Floor(pos.y) + 0.5f;
                velocity.y = Mathf.Clamp((lane - pos.y) * laneAssist, -speed, speed);
            }
            else if (dir.y != 0)
            {
                float lane = Mathf.Floor(pos.x) + 0.5f;
                velocity.x = Mathf.Clamp((lane - pos.x) * laneAssist, -speed, speed);
            }
            body.linearVelocity = velocity;
            IsMoving = dir != Vector2Int.zero;

            if (IsMoving && !hasMoved)
            {
                hasMoved = true;
                FirstMove?.Invoke();
            }

            HandlePush(dir);
            HandleFootsteps();
        }

        void HandlePush(Vector2Int dir)
        {
            if (dir == Vector2Int.zero)
            {
                pushTimer = 0f;
                return;
            }
            hits.Clear();
            int count = body.Cast((Vector2)dir, crateFilter, hits, 0.08f);
            PushableCrate crate = null;
            for (int i = 0; i < count && crate == null; i++)
                crate = hits[i].collider != null ? hits[i].collider.GetComponentInParent<PushableCrate>() : null;
            if (crate == null || crate.IsMoving)
            {
                pushTimer = 0f;
                return;
            }
            Vector2 offset = (Vector2)crate.transform.position - body.position;
            float perpendicular = dir.x != 0 ? Mathf.Abs(offset.y) : Mathf.Abs(offset.x);
            if (perpendicular > 0.3f)
            {
                pushTimer = 0f;
                return;
            }
            pushTimer += Time.fixedDeltaTime;
            if (pushTimer >= pushDelay)
            {
                crate.TryPush(dir);
                pushTimer = 0f;
            }
        }

        void HandleFootsteps()
        {
            if (!IsMoving || body.linearVelocity.sqrMagnitude < 1f)
            {
                stepTimer = footstepInterval * 0.5f;
                return;
            }
            stepTimer -= Time.fixedDeltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = footstepInterval;
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Footstep, 0.5f, 0.12f);
            }
        }

        public void Stop()
        {
            ControlsEnabled = false;
            if (body != null) body.linearVelocity = Vector2.zero;
            IsMoving = false;
        }

        /// <summary>Teleport (tests / QA tooling only).</summary>
        public void Teleport(Vector2 position)
        {
            body.position = position;
            transform.position = position;
            body.linearVelocity = Vector2.zero;
        }
    }
}
