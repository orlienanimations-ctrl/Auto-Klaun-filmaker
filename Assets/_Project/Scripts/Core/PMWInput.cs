using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PMW.Core
{
    /// <summary>Where an action is active. Used for conflict detection when rebinding.</summary>
    public enum InputCategory { Allgemein = 0, Spieler = 1, Kamera = 2, Regie = 3 }

    /// <summary>One rebindable action with a German label for the controls menu.</summary>
    public sealed class PMWAction
    {
        public string Id;
        public string Label;
        public InputCategory Category;
        public InputAction Action;
        public override string ToString() => Label;
    }

    /// <summary>
    /// All input actions of PMW, built in code on top of the Unity Input System. Every keyboard/mouse binding can be
    /// changed in the game (Einstellungen → Steuerung); overrides are saved to persistentDataPath/pmw_input.json.
    /// Gamepad bindings are fixed defaults.
    /// </summary>
    public static class PMWInput
    {
        public const string KeyboardMouse = "Keyboard&Mouse";
        public const string Gamepad = "Gamepad";
        const string FileName = "pmw_input.json";

        public static float MouseSensitivity = 0.12f;   // degrees per pixel
        public static float StickSensitivity = 160f;    // degrees per second
        public static bool InvertY;

        /// <summary>Set by the UI while a text field has focus, a menu captures keys, or a rebind is running.</summary>
        public static bool KeyboardBlockedByUI;
        public static bool PointerOverUI;

        static bool s_Built;
        static InputActionAsset s_Asset;
        static readonly List<PMWAction> s_All = new List<PMWAction>();
        public static IReadOnlyList<PMWAction> All { get { EnsureBuilt(); return s_All; } }
        public static bool IsBuilt => s_Built;
        public static InputActionAsset Asset { get { EnsureBuilt(); return s_Asset; } }
        public static event Action BindingsChanged;

        // ---- Player ---------------------------------------------------------------------------
        public static InputAction Move { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Emote1 { get; private set; }
        public static InputAction Emote2 { get; private set; }
        public static InputAction Emote3 { get; private set; }
        public static InputAction Emote4 { get; private set; }
        public static InputAction SwitchNext { get; private set; }
        public static InputAction SwitchPrev { get; private set; }
        public static InputAction NeedsPanel { get; private set; }
        public static InputAction Record { get; private set; }
        public static InputAction FlyDescend { get; private set; }
        public static InputAction AdminConsole { get; private set; }
        public static InputAction CommandConsole { get; private set; }

        // ---- Camera ---------------------------------------------------------------------------
        public static InputAction LookMouse { get; private set; }
        public static InputAction LookStick { get; private set; }
        public static InputAction Zoom { get; private set; }

        // ---- General --------------------------------------------------------------------------
        public static InputAction ToggleDirector { get; private set; }
        public static InputAction Pause { get; private set; }
        public static InputAction Help { get; private set; }

        // ---- Director -------------------------------------------------------------------------
        public static InputAction FlyMove { get; private set; }
        public static InputAction FlyUp { get; private set; }
        public static InputAction FlyDown { get; private set; }
        public static InputAction FlyFast { get; private set; }
        public static InputAction Grab { get; private set; }
        public static InputAction RotateHold { get; private set; }
        public static InputAction HeightUp { get; private set; }
        public static InputAction HeightDown { get; private set; }
        public static InputAction DeleteSelection { get; private set; }
        public static InputAction Focus { get; private set; }
        public static InputAction PlayPause { get; private set; }
        public static InputAction Cut { get; private set; }
        public static InputAction ToStart { get; private set; }
        public static InputAction Save { get; private set; }
        public static InputAction Confirm { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            if (s_Asset != null) s_Asset.Disable();
            s_Built = false;
            s_Asset = null;
            s_All.Clear();
            BindingsChanged = null;
            KeyboardBlockedByUI = false;
            PointerOverUI = false;
        }

        public static void EnsureBuilt()
        {
            if (s_Built) return;
            s_All.Clear();
            s_Asset = ScriptableObject.CreateInstance<InputActionAsset>();
            s_Asset.name = "PMW_Input";
            var player = s_Asset.AddActionMap("Player");
            var camera = s_Asset.AddActionMap("Camera");
            var general = s_Asset.AddActionMap("General");
            var director = s_Asset.AddActionMap("Director");

            // Player
            Move = Vector(player, "move", "Bewegen", InputCategory.Spieler, "w", "s", "a", "d", "<Gamepad>/leftStick");
            Jump = Button(player, "jump", "Springen / Bremsen", InputCategory.Spieler, "<Keyboard>/space", "<Gamepad>/buttonSouth");
            Sprint = Button(player, "sprint", "Rennen", InputCategory.Spieler, "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            Interact = Button(player, "interact", "Interagieren (Menü)", InputCategory.Spieler, "<Keyboard>/e", "<Gamepad>/buttonWest");
            Emote1 = Button(player, "emote1", "Emote 1", InputCategory.Spieler, "<Keyboard>/1", "<Gamepad>/dpad/up");
            Emote2 = Button(player, "emote2", "Emote 2", InputCategory.Spieler, "<Keyboard>/2", "<Gamepad>/dpad/right");
            Emote3 = Button(player, "emote3", "Emote 3", InputCategory.Spieler, "<Keyboard>/3", "<Gamepad>/dpad/down");
            Emote4 = Button(player, "emote4", "Emote 4", InputCategory.Spieler, "<Keyboard>/4", "<Gamepad>/dpad/left");
            SwitchNext = Button(player, "switch_next", "Nächster Charakter", InputCategory.Spieler, "<Keyboard>/c", "<Gamepad>/rightShoulder");
            SwitchPrev = Button(player, "switch_prev", "Vorheriger Charakter", InputCategory.Spieler, "<Keyboard>/x", "<Gamepad>/leftShoulder");
            NeedsPanel = Button(player, "needs", "Bedürfnisse anzeigen", InputCategory.Spieler, "<Keyboard>/n", "<Gamepad>/rightStickPress");
            Record = Button(player, "record", "Aufnahme starten/stoppen", InputCategory.Spieler, "<Keyboard>/r", "<Gamepad>/select");
            FlyDescend = Button(player, "fly_descend", "Flugmodus: runter (hoch = Springen)", InputCategory.Spieler, "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");

            // Camera
            LookMouse = Single(camera, "look_mouse", "Umsehen (Maus)", InputCategory.Kamera, InputActionType.Value, "<Mouse>/delta", null, rebindable: false);
            LookStick = Single(camera, "look_stick", "Umsehen (Stick)", InputCategory.Kamera, InputActionType.Value, null, "<Gamepad>/rightStick", rebindable: false);
            Zoom = Single(camera, "zoom", "Zoom (Mausrad)", InputCategory.Kamera, InputActionType.Value, "<Mouse>/scroll/y", null, rebindable: false);

            // General
            ToggleDirector = Button(general, "toggle_director", "Spiel ↔ Regie wechseln", InputCategory.Allgemein, "<Keyboard>/tab", "<Gamepad>/buttonNorth");
            Pause = Button(general, "pause", "Menü / Abbrechen", InputCategory.Allgemein, "<Keyboard>/escape", "<Gamepad>/start");
            Help = Button(general, "help", "Hilfe", InputCategory.Allgemein, "<Keyboard>/f1", null);
            AdminConsole = Button(general, "admin", "Admin Console", InputCategory.Allgemein, "<Keyboard>/f2", null);
            CommandConsole = Button(general, "commands", "Befehlskonsole", InputCategory.Allgemein, "<Keyboard>/f3", null);

            // Director
            FlyMove = Vector(director, "fly_move", "Kamera fliegen", InputCategory.Regie, "w", "s", "a", "d", null);
            FlyUp = Button(director, "fly_up", "Kamera hoch", InputCategory.Regie, "<Keyboard>/e", null);
            FlyDown = Button(director, "fly_down", "Kamera runter", InputCategory.Regie, "<Keyboard>/q", null);
            FlyFast = Button(director, "fly_fast", "Schnell fliegen", InputCategory.Regie, "<Keyboard>/leftShift", null);
            Grab = Button(director, "grab", "Greifen / Absetzen", InputCategory.Regie, "<Keyboard>/g", null);
            RotateHold = Button(director, "rotate", "Drehen (halten + Maus)", InputCategory.Regie, "<Keyboard>/r", null);
            HeightUp = Button(director, "height_up", "Auswahl höher", InputCategory.Regie, "<Keyboard>/pageUp", null);
            HeightUp.AddBinding("<Keyboard>/equals", groups: KeyboardMouse);
            HeightDown = Button(director, "height_down", "Auswahl tiefer", InputCategory.Regie, "<Keyboard>/pageDown", null);
            HeightDown.AddBinding("<Keyboard>/minus", groups: KeyboardMouse);
            DeleteSelection = Button(director, "delete", "Auswahl löschen", InputCategory.Regie, "<Keyboard>/delete", null);
            DeleteSelection.AddBinding("<Keyboard>/backspace", groups: KeyboardMouse); // Mac "delete" key
            Focus = Button(director, "focus", "Auf Auswahl fokussieren", InputCategory.Regie, "<Keyboard>/f", null);
            PlayPause = Button(director, "play", "Abspielen / Pause", InputCategory.Regie, "<Keyboard>/space", null);
            Cut = Button(director, "cut", "Schnitt am Cursor", InputCategory.Regie, "<Keyboard>/k", null);
            ToStart = Button(director, "to_start", "Zum Anfang", InputCategory.Regie, "<Keyboard>/home", null);
            ToStart.AddBinding("<Keyboard>/backquote", groups: KeyboardMouse);
            Confirm = Button(director, "confirm", "Bestätigen / Absetzen", InputCategory.Regie, "<Keyboard>/enter", null);
            Save = director.AddAction("save", InputActionType.Button);
            Save.AddCompositeBinding("OneModifier").With("Modifier", "<Keyboard>/ctrl", KeyboardMouse).With("Binding", "<Keyboard>/s", KeyboardMouse);
            Save.AddCompositeBinding("OneModifier").With("Modifier", "<Keyboard>/leftMeta", KeyboardMouse).With("Binding", "<Keyboard>/s", KeyboardMouse);
            Register("save", "Speichern (Strg/Cmd + S)", InputCategory.Regie, Save);

            LoadSettings();
            s_Asset.Enable();
            s_Built = true; // only after success, so a failed build is retried instead of leaving half-built actions
        }

        // ---- Builders -------------------------------------------------------------------------

        static InputAction Button(InputActionMap map, string id, string label, InputCategory cat, string key, string pad)
        {
            var a = map.AddAction(id, InputActionType.Button);
            if (!string.IsNullOrEmpty(key)) a.AddBinding(key, groups: KeyboardMouse);
            if (!string.IsNullOrEmpty(pad)) a.AddBinding(pad, groups: Gamepad);
            Register(id, label, cat, a);
            return a;
        }

        static InputAction Single(InputActionMap map, string id, string label, InputCategory cat, InputActionType type, string kbm, string pad, bool rebindable)
        {
            var a = map.AddAction(id, type);
            if (!string.IsNullOrEmpty(kbm)) a.AddBinding(kbm, groups: KeyboardMouse);
            if (!string.IsNullOrEmpty(pad)) a.AddBinding(pad, groups: Gamepad);
            if (rebindable) Register(id, label, cat, a);
            return a;
        }

        static InputAction Vector(InputActionMap map, string id, string label, InputCategory cat, string up, string down, string left, string right, string pad)
        {
            var a = map.AddAction(id, InputActionType.Value);
            a.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/" + up, KeyboardMouse).With("Down", "<Keyboard>/" + down, KeyboardMouse)
                .With("Left", "<Keyboard>/" + left, KeyboardMouse).With("Right", "<Keyboard>/" + right, KeyboardMouse);
            if (id == "move")
                a.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow", KeyboardMouse).With("Down", "<Keyboard>/downArrow", KeyboardMouse)
                    .With("Left", "<Keyboard>/leftArrow", KeyboardMouse).With("Right", "<Keyboard>/rightArrow", KeyboardMouse);
            if (!string.IsNullOrEmpty(pad)) a.AddBinding(pad, groups: Gamepad);
            Register(id, label, cat, a);
            return a;
        }

        static void Register(string id, string label, InputCategory cat, InputAction a) =>
            s_All.Add(new PMWAction { Id = id, Label = label, Category = cat, Action = a });

        // ---- Convenience accessors ----------------------------------------------------------

        public static Vector2 MoveVector => Blocked ? Vector2.zero : Vector2.ClampMagnitude(Move.ReadValue<Vector2>(), 1f);
        public static Vector2 FlyVector => Blocked ? Vector2.zero : Vector2.ClampMagnitude(FlyMove.ReadValue<Vector2>(), 1f);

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

        // ---- Raw mouse helpers (selection / fly look in Director) -----------------------------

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

        // ---- Bindings: display, conflicts, persistence ----------------------------------------

        /// <summary>Indices of the keyboard/mouse bindings of an action (composite parts, not the composite itself).</summary>
        public static List<int> KeyboardBindingIndices(InputAction a)
        {
            var list = new List<int>();
            var b = a.bindings;
            for (int i = 0; i < b.Count; i++)
            {
                if (b[i].isComposite) continue;
                string groups = b[i].groups ?? "";
                if (!groups.Contains(KeyboardMouse)) continue;
                // OneModifier composites are shown once (on their "Binding" part) with the modifier as prefix.
                if (b[i].isPartOfComposite && b[i].name == "Modifier") continue;
                list.Add(i);
            }
            return list;
        }

        public static string BindingLabel(InputAction a, int index)
        {
            var b = a.bindings[index];
            string key = a.GetBindingDisplayString(index);
            if (b.isPartOfComposite)
            {
                int head = index;
                while (head > 0 && a.bindings[head].isPartOfComposite) head--;
                string comp = a.bindings[head].GetNameOfComposite();
                if (comp == "OneModifier")
                {
                    for (int i = head + 1; i < a.bindings.Count && a.bindings[i].isPartOfComposite; i++)
                        if (a.bindings[i].name == "Modifier") return a.GetBindingDisplayString(i) + " + " + key;
                }
                return PartName(b.name) + ": " + key;
            }
            return key;
        }

        static string PartName(string part)
        {
            switch ((part ?? "").ToLowerInvariant())
            {
                case "up": return "Vor";
                case "down": return "Zurück";
                case "left": return "Links";
                case "right": return "Rechts";
                default: return part;
            }
        }

        /// <summary>Comparable key of a binding, including the modifier of OneModifier composites.</summary>
        public static string Signature(InputAction a, int index)
        {
            var b = a.bindings[index];
            string path = (b.effectivePath ?? "").ToLowerInvariant();
            if (!b.isPartOfComposite) return path;
            int head = index;
            while (head > 0 && a.bindings[head].isPartOfComposite) head--;
            if (a.bindings[head].GetNameOfComposite() == "OneModifier")
                for (int i = head + 1; i < a.bindings.Count && a.bindings[i].isPartOfComposite; i++)
                    if (a.bindings[i].name == "Modifier") return (a.bindings[i].effectivePath ?? "").ToLowerInvariant() + "+" + path;
            return path;
        }

        /// <summary>Two categories conflict when both can be active at the same time.</summary>
        public static bool CategoriesOverlap(InputCategory a, InputCategory b)
        {
            if (a == b || a == InputCategory.Allgemein || b == InputCategory.Allgemein) return true;
            return (a == InputCategory.Spieler && b == InputCategory.Kamera) || (a == InputCategory.Kamera && b == InputCategory.Spieler);
        }

        public struct Conflict
        {
            public PMWAction Other;
            public int OtherIndex;
        }

        public static List<Conflict> FindConflicts(PMWAction action, int index)
        {
            var result = new List<Conflict>();
            string sig = Signature(action.Action, index);
            if (string.IsNullOrEmpty(sig)) return result;
            foreach (var other in All)
            {
                if (!CategoriesOverlap(action.Category, other.Category)) continue;
                foreach (int j in KeyboardBindingIndices(other.Action))
                {
                    if (other == action && j == index) continue;
                    if (Signature(other.Action, j) == sig) result.Add(new Conflict { Other = other, OtherIndex = j });
                }
            }
            return result;
        }

        public static void ApplyOverride(InputAction a, int index, string path)
        {
            a.ApplyBindingOverride(index, path);
            BindingsChanged?.Invoke();
        }

        public static void ResetAction(PMWAction a)
        {
            a.Action.RemoveAllBindingOverrides();
            BindingsChanged?.Invoke();
        }

        public static void ResetAll()
        {
            s_Asset.RemoveAllBindingOverrides();
            MouseSensitivity = 0.12f;
            StickSensitivity = 160f;
            InvertY = false;
            BindingsChanged?.Invoke();
        }

        [Serializable]
        sealed class SavedInput
        {
            public int Version = 1;
            public string Overrides;
            public float MouseSensitivity = 0.12f;
            public float StickSensitivity = 160f;
            public bool InvertY;
        }

        static string SettingsPath => Path.Combine(Application.persistentDataPath, FileName);

        public static void SaveSettings()
        {
            EnsureBuilt();
            var data = new SavedInput
            {
                Overrides = s_Asset.SaveBindingOverridesAsJson(),
                MouseSensitivity = MouseSensitivity,
                StickSensitivity = StickSensitivity,
                InvertY = InvertY
            };
            try { FileIO.WriteAllTextAtomic(SettingsPath, JsonUtility.ToJson(data, true)); }
            catch (Exception e) { PMWLog.Warn("Steuerung konnte nicht gespeichert werden: " + e.Message); }
        }

        /// <summary>Loads saved overrides (also used to discard unsaved changes).</summary>
        public static void LoadSettings()
        {
            if (s_Asset == null) return;
            s_Asset.RemoveAllBindingOverrides();
            try
            {
                if (!File.Exists(SettingsPath)) return;
                var data = JsonUtility.FromJson<SavedInput>(File.ReadAllText(SettingsPath));
                if (data == null) return;
                if (!string.IsNullOrEmpty(data.Overrides)) s_Asset.LoadBindingOverridesFromJson(data.Overrides);
                MouseSensitivity = data.MouseSensitivity > 0f ? data.MouseSensitivity : 0.12f;
                StickSensitivity = data.StickSensitivity > 0f ? data.StickSensitivity : 160f;
                InvertY = data.InvertY;
            }
            catch (Exception e) { PMWLog.Warn("Gespeicherte Steuerung ungültig – Standard wird verwendet: " + e.Message); }
            finally { BindingsChanged?.Invoke(); }
        }
    }
}
