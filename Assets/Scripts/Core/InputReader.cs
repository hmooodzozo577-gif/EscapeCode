using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EscapeCode
{
    /// <summary>
    /// Keyboard input abstraction. Uses the Input System package when it is enabled and falls back to the
    /// legacy Input Manager otherwise. Movement is strictly four-directional: the most recently pressed
    /// direction that is still held wins, which keeps crate pushing unambiguous.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        /// <summary>When set (QA autopilot / tests) it replaces the keyboard movement direction.</summary>
        public static Vector2Int? OverrideMove;

        public Vector2Int Move { get; private set; }
        public bool PausePressed { get; private set; }
        public bool RestartPressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool SpacePressed { get; private set; }
        public bool AnyKeyPressed { get; private set; }
        public bool NavigatePressed { get; private set; }

        static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        readonly List<Vector2Int> held = new List<Vector2Int>(4);
        readonly bool[] down = new bool[4];
        readonly bool[] pressed = new bool[4];

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            ReadDevice();
            for (int i = 0; i < 4; i++)
            {
                var d = Directions[i];
                if (!down[i]) { held.Remove(d); continue; }
                if (pressed[i] || !held.Contains(d))
                {
                    held.Remove(d);
                    held.Add(d);
                }
            }
            var keyboardMove = held.Count > 0 ? held[held.Count - 1] : Vector2Int.zero;
            Move = OverrideMove ?? keyboardMove;
        }

        void ReadDevice()
        {
            PausePressed = RestartPressed = ConfirmPressed = SpacePressed = AnyKeyPressed = NavigatePressed = false;
            for (int i = 0; i < 4; i++) down[i] = pressed[i] = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                down[0] = kb.wKey.isPressed || kb.upArrowKey.isPressed;
                down[1] = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                down[2] = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                down[3] = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
                pressed[0] = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                pressed[1] = kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                pressed[2] = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                pressed[3] = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                PausePressed = kb.escapeKey.wasPressedThisFrame;
                RestartPressed = kb.rKey.wasPressedThisFrame;
                SpacePressed = kb.spaceKey.wasPressedThisFrame;
                ConfirmPressed = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || SpacePressed;
                NavigatePressed = pressed[0] || pressed[1] || pressed[2] || pressed[3] || kb.tabKey.wasPressedThisFrame;
                AnyKeyPressed = kb.anyKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) AnyKeyPressed = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            down[0] = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            down[1] = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            down[2] = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            down[3] = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            pressed[0] = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            pressed[1] = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
            pressed[2] = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            pressed[3] = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            PausePressed = Input.GetKeyDown(KeyCode.Escape);
            RestartPressed = Input.GetKeyDown(KeyCode.R);
            SpacePressed = Input.GetKeyDown(KeyCode.Space);
            ConfirmPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || SpacePressed;
            NavigatePressed = pressed[0] || pressed[1] || pressed[2] || pressed[3] || Input.GetKeyDown(KeyCode.Tab);
            AnyKeyPressed = Input.anyKeyDown;
#endif
        }

        /// <summary>Static convenience accessor that is safe before the reader exists.</summary>
        public static Vector2Int CurrentMove => Instance != null ? Instance.Move : (OverrideMove ?? Vector2Int.zero);
    }
}
