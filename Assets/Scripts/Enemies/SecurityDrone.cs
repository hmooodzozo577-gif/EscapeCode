using System.Collections.Generic;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Hovering security drone following fixed waypoints at a constant, predictable speed (ping-pong or
    /// loop). No path finding, no combat. It spots ECHO – and fails the level – when ECHO is
    /// <list type="bullet">
    /// <item>inside the red <b>scan cone</b> in front of it (range <see cref="visionRange"/>, half-angle
    /// <see cref="visionHalfAngle"/>) with a clear line of sight (walls, pillars and closed gates block it), or</item>
    /// <item>inside the red <b>warning ring</b> around it (<see cref="alertRadius"/>), in any direction, or</item>
    /// <item>touching it.</item>
    /// </list>
    /// The drone always faces the patrol point it is heading to, so it turns around as soon as it reaches an end.
    /// The cone and ring sprites are scaled to these values, so what the player sees is what the drone detects.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class SecurityDrone : MonoBehaviour
    {
        public static readonly List<SecurityDrone> All = new List<SecurityDrone>();
        /// <summary>QA / test switch: when true the drone never spots or catches the player.</summary>
        public static bool IgnorePlayer;

        public Vector2[] waypoints = new Vector2[0];
        public float speed = 1.8f;
        public bool loop;
        public float waitAtWaypoint = 0.35f;
        [Tooltip("Decorative drones (main menu) always move, never hum and never detect.")]
        public bool decorative;

        [Tooltip("Spawn between the patrol points (design package levels) instead of at waypoint 0.")]
        public bool hasStartPosition;
        public Vector2 startPosition;
        public bool startFacingRight = true;

        [Header("Surveillance")]
        [Tooltip("Length of the red scan cone in tiles.")]
        public float visionRange = 4f;
        [Tooltip("Half of the cone's opening angle in degrees (matches the package cone sprite).")]
        public float visionHalfAngle = 23.5f;
        [Tooltip("Radius of the red warning ring in tiles: entering it is detected in every direction.")]
        public float alertRadius = 1.25f;
        [Tooltip("ECHO's body: the ring catches ECHO once its centre is this much beyond the ring line.")]
        public float bodyAllowance = 0.1f;

        [Header("Visuals")]
        public Transform cone;
        public SpriteRenderer ring;
        public SpriteRenderer bodyRenderer;
        public Sprite[] patrolLeft, patrolRight, hover, idle, alert;
        public float animFps = 10f;
        public AudioSource hum;
        public float humVolume = 0.35f;

        Rigidbody2D body;
        int targetIndex = 1;
        int direction = 1;
        float waitTimer;
        Vector2 heading = Vector2.right;
        float coneAngle;
        float animTime;
        bool alerted;
        Color ringColor = Color.white;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (hasStartPosition && waypoints.Length >= 2)
            {
                body.position = startPosition;
                transform.position = startPosition;
                // head towards the patrol point that lies in the facing direction
                float face = startFacingRight ? 1f : -1f;
                targetIndex = (waypoints[1].x - waypoints[0].x) * face > 0f ? 1 : 0;
                direction = targetIndex == 0 ? -1 : 1;
                heading = new Vector2(face, 0f);
            }
            else if (waypoints.Length > 0)
            {
                body.position = waypoints[0];
                transform.position = waypoints[0];
                if (waypoints.Length > 1) heading = (waypoints[1] - waypoints[0]).normalized;
            }
            coneAngle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
            if (decorative && hum != null) hum.enabled = false;
            if (ring != null) ringColor = ring.color;
            ApplySurveillanceVisuals();
        }

        /// <summary>Scales the cone and ring sprites to <see cref="visionRange"/> and <see cref="alertRadius"/>.</summary>
        public void ApplySurveillanceVisuals()
        {
            if (cone != null)
            {
                var sr = cone.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && sr.sprite.bounds.size.x > 0f)
                    cone.localScale = Vector3.one * (visionRange / sr.sprite.bounds.size.x);
            }
            if (ring != null && ring.sprite != null && ring.sprite.bounds.size.x > 0f)
                ring.transform.localScale = Vector3.one * (2f * alertRadius / ring.sprite.bounds.size.x);
        }

        /// <summary>Switches to the alert animation (after spotting ECHO).</summary>
        public void Alert()
        {
            alerted = true;
            animTime = 0f;
        }

        void AnimateBody()
        {
            if (bodyRenderer == null) return;
            animTime += Time.deltaTime;
            Sprite[] set;
            if (alerted) set = alert;
            else if (!Active) set = idle;
            else if (waitTimer > 0f) set = hover;
            else if (heading.x > 0.1f) set = patrolRight;
            else if (heading.x < -0.1f) set = patrolLeft;
            else set = hover;
            if (set == null || set.Length == 0) return;
            float fps = alerted ? 12f : !Active ? 2f : animFps;
            bodyRenderer.sprite = set[(int)(animTime * fps) % set.Length];
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        bool Active => decorative || (LevelManager.Instance != null && LevelManager.Instance.State == LevelState.Playing)
                                   || (LevelManager.Instance != null && LevelManager.Instance.State == LevelState.Failed);

        void FixedUpdate()
        {
            if (Active && waypoints.Length >= 2)
            {
                Step(Time.fixedDeltaTime, ref targetIndex, ref direction, ref waitTimer, out Vector2 next, body.position);
                heading = FacingAt(targetIndex, next, heading);
                body.MovePosition(next);
                LookForPlayer(next);
            }
        }

        /// <summary>The drone faces the patrol point it is heading to (it turns as soon as it reaches an end).</summary>
        Vector2 FacingAt(int index, Vector2 from, Vector2 fallback)
        {
            Vector2 d = waypoints[index] - from;
            return d.sqrMagnitude > 0.000001f ? d.normalized : fallback;
        }

        /// <summary>Advances a patrol state by dt (shared by movement and prediction).</summary>
        void Step(float dt, ref int index, ref int dir, ref float wait, out Vector2 position, Vector2 from)
        {
            position = from;
            float remaining = dt;
            int guard = 0;
            while (remaining > 0f && guard++ < 8)
            {
                if (wait > 0f)
                {
                    float w = Mathf.Min(wait, remaining);
                    wait -= w;
                    remaining -= w;
                    continue;
                }
                Vector2 target = waypoints[index];
                float dist = Vector2.Distance(position, target);
                float travel = speed * remaining;
                if (travel < dist)
                {
                    position = Vector2.MoveTowards(position, target, travel);
                    remaining = 0f;
                }
                else
                {
                    position = target;
                    remaining -= speed > 0f ? dist / speed : remaining;
                    wait = waitAtWaypoint;
                    AdvanceIndex(ref index, ref dir);
                }
            }
        }

        void AdvanceIndex(ref int index, ref int dir)
        {
            if (loop)
            {
                index = (index + 1) % waypoints.Length;
                return;
            }
            if (index + dir >= waypoints.Length || index + dir < 0) dir = -dir;
            index += dir;
        }

        // ------------------------------------------------------------------ detection
        /// <summary>
        /// True if a drone at <paramref name="from"/> facing <paramref name="facing"/> detects <paramref name="point"/>.
        /// <paramref name="margin"/> (tiles) and <paramref name="extraAngle"/> (degrees) widen the zone for safety checks.
        /// </summary>
        public bool Detects(Vector2 from, Vector2 facing, Vector2 point, float margin = 0f, float extraAngle = 0f)
        {
            Vector2 d = point - from;
            float dist = d.magnitude;
            if (dist < alertRadius + bodyAllowance + margin) return true;               // warning ring
            if (dist > visionRange + margin || facing.sqrMagnitude < 0.0001f) return false;
            if (Vector2.Angle(facing, d) > visionHalfAngle + extraAngle) return false;  // outside the cone
            return !Physics2D.Linecast(from, point, Layers.SightBlockMask);              // line of sight
        }

        /// <summary>True if the drone currently detects <paramref name="point"/>.</summary>
        public bool Detects(Vector2 point) => Detects(Position, heading, point);

        void LookForPlayer(Vector2 from)
        {
            if (decorative || IgnorePlayer) return;
            var level = LevelManager.Instance;
            if (level == null || !level.IsPlaying || level.player == null) return;
            Vector2 p = level.player.Body.position;
            if (Detects(from, heading, p)) Catch(p);
        }

        void Catch(Vector2 playerPosition)
        {
            var level = LevelManager.Instance;
            if (level == null || !level.IsPlaying) return;
            Alert();
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            if (config != null)
                FxAnimation.Play(config.fx.droneCollision, 15f, playerPosition, SortOrder.Effects);
            level.Fail(FailReason.Drone);
        }

        // ------------------------------------------------------------------ prediction (QA autopilot)
        /// <summary>Position and facing of the drone after <paramref name="seconds"/> of play.</summary>
        public void PredictState(float seconds, out Vector2 position, out Vector2 facing)
        {
            if (waypoints.Length < 2 || body == null)
            {
                position = Position;
                facing = heading;
                return;
            }
            int index = targetIndex, dir = direction;
            float wait = waitTimer;
            Step(seconds, ref index, ref dir, ref wait, out position, body.position);
            facing = FacingAt(index, position, heading);
        }

        /// <summary>Where the drone will be after <paramref name="seconds"/> of play.</summary>
        public Vector2 PredictPosition(float seconds)
        {
            PredictState(seconds, out Vector2 position, out _);
            return position;
        }

        /// <summary>Whether the drone would detect <paramref name="point"/> after <paramref name="seconds"/>, with safety margins.</summary>
        public bool WouldDetect(Vector2 point, float seconds, float margin, float extraAngle = 6f)
        {
            PredictState(seconds, out Vector2 position, out Vector2 facing);
            return Detects(position, facing, point, margin, extraAngle);
        }

        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public Vector2 Facing => heading;

        void Update()
        {
            AnimateBody();
            if (cone != null)
            {
                // the logical facing flips instantly at the patrol ends; the sprite follows in about 0.1 s
                float target = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
                coneAngle = Mathf.MoveTowardsAngle(coneAngle, target, 1800f * Time.deltaTime);
                cone.rotation = Quaternion.Euler(0f, 0f, coneAngle);
            }
            if (ring != null)
            {
                var c = ringColor;
                c.a *= alerted ? 1f : 0.8f + 0.2f * Mathf.Sin(Time.time * 4f);
                ring.color = c;
            }
            if (hum != null && hum.enabled)
            {
                bool shouldPlay = Time.timeScale > 0f && Active;
                hum.volume = AudioManager.LoopVolume(humVolume);
                if (shouldPlay && !hum.isPlaying) hum.Play();
                else if (!shouldPlay && hum.isPlaying) hum.Pause();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (decorative || IgnorePlayer || !other.CompareTag("Player")) return;
            Catch(other.transform.position);
        }
    }
}
