using UnityEngine;
using UnityEngine.InputSystem;

namespace RideADino
{
    /// <summary>
    /// Merges on-screen touch controls and keyboard/mouse into one place (Input System only project).
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class InputHub : MonoBehaviour
    {
        public static InputHub I { get; private set; }

        public Vector2 JoystickMove { get; set; }
        public Vector2 TouchLookDelta { get; set; }

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool RidePressed { get; private set; }   // Q: ride / put away your best pet (hotbar slot 1)
        public bool BlockGameplay { get; set; }

        bool uiJumpPressed, uiJumpHeld, uiInteract;

        void Awake() { I = this; }

        public void PressJump() { uiJumpPressed = true; }
        public void SetJumpHeld(bool held) { uiJumpHeld = held; if (held) uiJumpPressed = true; }
        public void PressInteract() { uiInteract = true; }

        void Update()
        {
            Vector2 mv = JoystickMove;
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 k = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1;
                if (k.sqrMagnitude > 0.01f) mv = k.normalized;
            }
            Move = BlockGameplay ? Vector2.zero : Vector2.ClampMagnitude(mv, 1f);

            Vector2 look = TouchLookDelta;
            TouchLookDelta = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) look += mouse.delta.ReadValue() * 0.6f;
            Look = look;

            bool kbJump = kb != null && kb.spaceKey.wasPressedThisFrame;
            bool kbJumpHeld = kb != null && kb.spaceKey.isPressed;
            bool kbInteract = kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame);

            JumpPressed = !BlockGameplay && (uiJumpPressed || kbJump);
            JumpHeld = !BlockGameplay && (uiJumpHeld || kbJumpHeld);
            InteractPressed = !BlockGameplay && (uiInteract || kbInteract);
            RidePressed = !BlockGameplay && kb != null && kb.qKey.wasPressedThisFrame;
            uiJumpPressed = false;
            uiInteract = false;
        }
    }
}
