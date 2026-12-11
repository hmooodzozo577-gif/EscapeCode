using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// ECHO animation from the design package: idle (6 frames, 6 fps) and walk (6 frames, 10 fps) in four
    /// facings, plus one-shot actions (collect, damage, victory at 12/12/10 fps). Reads
    /// <see cref="PlayerMovement"/> when present, otherwise infers motion from the transform
    /// (decorative ECHO in the main menu).
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public Sprite[] idleDown, idleUp, idleLeft, idleRight;
        public Sprite[] walkDown, walkUp, walkLeft, walkRight;
        public Sprite[] collect, damage, victory;
        public float idleFps = 6f;
        public float walkFps = 10f;
        public float actionFps = 12f;
        public bool unscaledTime;

        PlayerMovement movement;
        Vector3 lastPosition;
        Vector2Int facing = Vector2Int.down;
        float timer;
        bool wasMoving;
        Sprite[] oneShot;
        float oneShotFps;
        float oneShotTime;
        bool holdLastFrame;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            lastPosition = transform.position;
        }

        public void ForceFacing(Vector2Int dir) => facing = dir;

        /// <summary>Plays an action animation over the idle/walk cycle (optionally freezing on the last frame).</summary>
        public void PlayOneShot(Sprite[] frames, float fps = 0f, bool hold = false)
        {
            if (frames == null || frames.Length == 0) return;
            oneShot = frames;
            oneShotFps = fps > 0f ? fps : actionFps;
            oneShotTime = 0f;
            holdLastFrame = hold;
        }

        void Update()
        {
            float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (spriteRenderer == null) return;

            if (oneShot != null)
            {
                oneShotTime += dt;
                int i = (int)(oneShotTime * oneShotFps);
                if (i < oneShot.Length || holdLastFrame)
                {
                    spriteRenderer.sprite = oneShot[Mathf.Min(i, oneShot.Length - 1)];
                    return;
                }
                oneShot = null;
            }

            bool moving;
            if (movement != null)
            {
                moving = movement.IsMoving && movement.ControlsEnabled;
                facing = movement.Facing;
            }
            else
            {
                Vector3 delta = transform.position - lastPosition;
                moving = delta.sqrMagnitude > 0.000001f && dt > 0f;
                if (moving) facing = GridUtil.Round(delta);
            }
            lastPosition = transform.position;
            if (moving != wasMoving) timer = 0f;
            wasMoving = moving;
            timer += dt;

            Sprite[] set;
            if (facing.y > 0) set = moving ? walkUp : idleUp;
            else if (facing.y < 0) set = moving ? walkDown : idleDown;
            else if (facing.x < 0) set = moving ? walkLeft : idleLeft;
            else set = moving ? walkRight : idleRight;
            if (set == null || set.Length == 0) return;
            spriteRenderer.sprite = set[(int)(timer * (moving ? walkFps : idleFps)) % set.Length];
        }
    }
}
