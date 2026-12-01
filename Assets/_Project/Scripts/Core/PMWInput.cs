using UnityEngine;
using UnityEngine.InputSystem;

namespace PMW.Core
{
    /// <summary>
    /// All input actions are built in code: no .inputactions asset to create or assign.
    /// Keyboard/Mouse and Gamepad are bound in parallel.
    /// </summary>
    public static class PMWInput
    {
        public static float MouseSensitivity = 0.12f;   // degrees per pixel
        public static float StickSensitivity = 160f;    // degrees per second
        public static bool InvertY;

        /// <summary>Set by the UI while a text field has focus or the pointer is over a panel.</summary>
        public static bool KeyboardBlockedByUI;
        public static bool PointerOverUI;

        static bool s_Built;
        static InputActionMap s_Map;

        public static InputAction Move { get; private set; }
        public static InputAction LookMouse { get; private set; }
        public static InputAction LookStick { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Record { get; private set; }
        public static InputAction ToggleDirector { get; private set; }
        public static InputAction Pause { get; private set; }
        public static InputAction Zoom { get; private set; }
        public static InputAction Emote1 { get; private set; }
        public static InputAction Emote2 { get; private set; }
        public static InputAction Emote3 { get; private set; }
        public static InputAction Emote4 { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Built = false;
            s_Map = null;
            KeyboardBlockedByUI = false;
            PointerOverUI = false;
        }

        public static void EnsureBuilt()
        {
            if (s_Built) return;
            s_Built = true;
            s_Map = new InputActionMap("PMW");

            Move = s_Map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            LookMouse = s_Map.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            LookStick = s_Map.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            Jump = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            Interact = Button("Interact", "<Keyboard>/f", "<Gamepad>/buttonWest");
            Record = Button("Record", "<Keyboard>/r", "<Gamepad>/select");
            ToggleDirector = Button("ToggleDirector", "<Keyboard>/tab", "<Gamepad>/buttonNorth");
            Pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            Emote1 = Button("Emote1", "<Keyboard>/1", "<Gamepad>/dpad/up");
            Emote2 = Button("Emote2", "<Keyboard>/2", "<Gamepad>/dpad/right");
            Emote3 = Button("Emote3", "<Keyboard>/3", "<Gamepad>/dpad/down");
            Emote4 = Button("Emote4", "<Keyboard>/4", "<Gamepad>/dpad/left");

            Zoom = s_Map.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");

            s_Map.Enable();
        }

        static InputAction Button(string name, string key, string pad)
        {
            var a = s_Map.AddAction(name, InputActionType.Button, key);
            a.AddBinding(pad);
            return a;
        }

        // ---- Convenience accessors ----------------------------------------------------------

        public static Vector2 MoveVector => Blocked ? Vector2.zero : Vector2.ClampMagnitude(Move.ReadValue<Vector2>(), 1f);

        /// <summary>Look delta in degrees for this frame (x = yaw, y = pitch).</summary>
        public static Vector2 LookDelta(float dt)
        {
            if (Blocked) return Vector2.zero;
            Vector2 d = LookMouse.ReadValue<Vector2>() * MouseSensitivity + LookStick.ReadValue<Vector2>() * StickSensitivity * dt;
            if (InvertY) d.y = -d.y;
            return d;
        }

        public static bool Pressed(InputAction a) => !Blocked && a != null && a.WasPressedThisFrame();
        public static bool Held(InputAction a) => !Blocked && a != null && a.IsPressed();

        static bool Blocked => KeyboardBlockedByUI;

        // ---- Raw device helpers (used by Director tools) -----------------------------------

        public static bool KeyHeld(Key k) => !KeyboardBlockedByUI && Keyboard.current != null && Keyboard.current[k].isPressed;
        public static bool KeyPressed(Key k) => !KeyboardBlockedByUI && Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        public static bool Ctrl => KeyHeld(Key.LeftCtrl) || KeyHeld(Key.RightCtrl);
        public static bool Shift => KeyHeld(Key.LeftShift) || KeyHeld(Key.RightShift);

        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        public static float MouseScroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        public static bool LeftClick => !PointerOverUI && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool LeftReleased => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        public static bool RightHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool RightDown => !PointerOverUI && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
