using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.App
{
    /// <summary>
    /// Complete runtime UI in immediate mode (IMGUI): no Canvas, prefabs, fonts or UI assets to set up.
    /// Split into partial files: PMWUI (frame, menus, HUD), PMWUI.Director, PMWUI.Timeline, PMWUI.Export.
    /// </summary>
    public sealed partial class PMWUI : MonoBehaviour
    {
        AppController _app;
        float _scale = 1f;
        float W => Screen.width / _scale;
        float H => Screen.height / _scale;

        readonly List<Rect> _panels = new List<Rect>();
        readonly List<(string text, float until)> _toasts = new List<(string, float)>();
        SubscriptionBag _subs;

        bool _pauseOpen;
        bool _settingsOpen;
        bool _helpOpen;
        string _newName = "Mein Film";
        List<ProductionInfo> _productions;
        Vector2 _menuScroll;
        string _confirmDelete;

        void Awake()
        {
            _app = GetComponent<AppController>();
            _subs = new SubscriptionBag();
            _subs.Add(EventBus.Subscribe<NotificationEvent>(e => _toasts.Add((e.Text, Time.unscaledTime + Mathf.Max(1f, e.Seconds)))));
            _subs.Add(EventBus.Subscribe<ModeChangedEvent>(e => { _pauseOpen = false; _productions = null; }));
        }

        void OnDestroy() => _subs?.Dispose();

        void Update()
        {
            if (PMWRebinder.IsBusy) return;
            UpdateAdminToggles();
            if (PMWInput.Pressed(PMWInput.Help) && _app.Mode != AppMode.MainMenu) _helpOpen = !_helpOpen;
            if (_app.Mode == AppMode.Play && PMWInput.Pressed(PMWInput.NeedsPanel)) _needsExpanded = !_needsExpanded;
            bool menuUsedEscape = _app.Player.MenuOpen || _app.Player.MenuClosedFrame == Time.frameCount;
            if (_app.Mode == AppMode.Play && PMWInput.Pressed(PMWInput.Pause) && !menuUsedEscape)
            {
                _pauseOpen = !_pauseOpen;
                PMWInput.SetCursorLocked(!_pauseOpen);
                Time.timeScale = _pauseOpen ? 0f : 1f;
            }
            if (_app.Mode != AppMode.Play && Time.timeScale == 0f) Time.timeScale = 1f;
        }

        void OnGUI()
        {
            Theme.Ensure();
            _scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 2.5f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));
            GUI.skin.label.wordWrap = true;

            if (Event.current.type == EventType.Layout) _panels.Clear();

            switch (_app.Mode)
            {
                case AppMode.MainMenu: DrawMainMenu(); break;
                case AppMode.Play: DrawPlayHud(); if (_pauseOpen) DrawPauseMenu(); break;
                case AppMode.Director: DrawDirector(); break;
                case AppMode.Export: DrawExportProgress(); break;
            }
            if (_app.Mode == AppMode.Play) DrawInteractionPrompts();
            if (_adminOpen) DrawAdmin();
            if (_settingsOpen) DrawSettings();
            if (_helpOpen) DrawHelp();
            DrawToasts();

            if (Event.current.type == EventType.Repaint)
            {
                PMWInput.KeyboardBlockedByUI = GUIUtility.keyboardControl != 0 || PMWRebinder.IsBusy;
                var mp = Event.current.mousePosition;
                bool over = false;
                foreach (var r in _panels) if (r.Contains(mp)) { over = true; break; }
                PMWInput.PointerOverUI = over;
            }
            // Clicking the 3D view releases text field focus.
            if (Event.current.type == EventType.MouseDown && !PMWInput.PointerOverUI) GUIUtility.keyboardControl = 0;
        }

        Rect Panel(Rect r, string title = null)
        {
            _panels.Add(r);
            GUI.Box(r, GUIContent.none, Theme.Panel);
            if (!string.IsNullOrEmpty(title)) GUI.Label(new Rect(r.x + 12, r.y + 8, r.width - 24, 28), title, Theme.Header);
            return r;
        }

        // ---- Main menu ------------------------------------------------------------------------

        void DrawMainMenu()
        {
            GUI.Label(new Rect(60, 60, 900, 80), "POLYGON MOVIE WORLD", Theme.Title);
            GUI.Label(new Rect(64, 135, 900, 30), "Spielen · Aufnehmen · Regie führen · Exportieren", Theme.Sub);

            var r = Panel(new Rect(60, 200, 520, H - 280), "Produktionen");
            float y = r.y + 50;
            GUI.Label(new Rect(r.x + 16, y, 120, 30), "Neuer Film:");
            _newName = GUI.TextField(new Rect(r.x + 130, y, 230, 32), _newName, 40);
            if (GUI.Button(new Rect(r.x + 370, y, 134, 32), "Erstellen", Theme.Accent)) _app.NewProduction(_newName);
            y += 50;

            if (_productions == null) _productions = ProductionStore.List();
            var view = new Rect(r.x + 10, y, r.width - 20, r.yMax - y - 60);
            var content = new Rect(0, 0, view.width - 20, Mathf.Max(view.height, _productions.Count * 56));
            _menuScroll = GUI.BeginScrollView(view, _menuScroll, content);
            float iy = 0;
            if (_productions.Count == 0) GUI.Label(new Rect(8, 8, content.width, 40), "Noch keine Produktionen.", Theme.Sub);
            foreach (var p in _productions)
            {
                GUI.Box(new Rect(0, iy, content.width, 50), GUIContent.none, Theme.Row);
                GUI.Label(new Rect(10, iy + 4, 250, 24), p.Name, Theme.Bold);
                GUI.Label(new Rect(10, iy + 26, 300, 20), $"{p.SceneName} · {p.Duration:0.0}s · {p.ModifiedUtc}", Theme.Small);
                if (_confirmDelete == p.Name)
                {
                    if (GUI.Button(new Rect(content.width - 230, iy + 10, 110, 30), "Wirklich?", Theme.Danger)) { _app.DeleteProduction(p.Name); _productions = null; _confirmDelete = null; break; }
                    if (GUI.Button(new Rect(content.width - 112, iy + 10, 100, 30), "Nein")) _confirmDelete = null;
                }
                else
                {
                    if (GUI.Button(new Rect(content.width - 230, iy + 10, 110, 30), "Laden", Theme.Accent)) { _app.LoadProduction(p.Name); break; }
                    if (GUI.Button(new Rect(content.width - 112, iy + 10, 100, 30), "Löschen")) _confirmDelete = p.Name;
                }
                iy += 56;
            }
            GUI.EndScrollView();

            float by = r.yMax - 48;
            if (_app.HasProduction && GUI.Button(new Rect(r.x + 16, by, 150, 34), "Fortsetzen", Theme.Accent)) _app.EnterPlay();
            if (GUI.Button(new Rect(r.x + 176, by, 150, 34), "Einstellungen")) _settingsOpen = !_settingsOpen;
            if (GUI.Button(new Rect(r.x + 336, by, 168, 34), "Beenden")) _app.QuitApp();

            if (_app.SetupProblems.Count > 0)
            {
                var pr = Panel(new Rect(W - 520, 200, 460, 40 + _app.SetupProblems.Count * 44), "Einrichtung unvollständig");
                float py = pr.y + 44;
                foreach (var s in _app.SetupProblems) { GUI.Label(new Rect(pr.x + 16, py, pr.width - 32, 40), "- " + s, Theme.Warn); py += 44; }
            }
        }

        // ---- Play HUD -------------------------------------------------------------------------

        void DrawPlayHud()
        {
            var mission = _app.Missions.Active;
            if (mission != null)
            {
                var r = Panel(new Rect(20, 20, 420, 92));
                GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 26), mission.Title, Theme.Bold);
                var obj = _app.Missions.ActiveObjective;
                if (obj != null) GUI.Label(new Rect(r.x + 14, r.y + 38, r.width - 28, 50), "> " + obj.Description);
            }

            if (_app.Recorder.IsRecording)
            {
                bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
                var r = Panel(new Rect(W - 300, 20, 280, 50));
                GUI.Label(new Rect(r.x + 14, r.y + 10, 260, 30),
                    (blink ? "o " : "  ") + (_app.LayeredRecording ? "EBENE " : "REC ") + FormatTime(_app.Recorder.Elapsed), Theme.Rec);
            }

            DrawNeedsHud();
            if (_app.Player.MenuOpen) DrawInteractionMenu();
            else if (!string.IsNullOrEmpty(_app.Player.Prompt))
                GUI.Label(new Rect(W / 2 - 260, H - 160, 520, 40), _app.Player.Prompt, Theme.Prompt);

            GUI.Label(new Rect(20, H - 40, W - 40, 30),
                $"[{K(PMWInput.Interact)}] Interagieren   [{K(PMWInput.SwitchNext)}/{K(PMWInput.SwitchPrev)}] Figur wechseln   [{K(PMWInput.Record)}] Aufnahme   " +
                $"[{K(PMWInput.ToggleDirector)}] Regie   [{K(PMWInput.NeedsPanel)}] Bedürfnisse   [{K(PMWInput.AdminConsole)}] Admin   [{K(PMWInput.Pause)}] Menü   [{K(PMWInput.Help)}] Hilfe", Theme.Small);

        }

        void DrawPauseMenu()
        {
            var r = Panel(new Rect(W / 2 - 180, H / 2 - 170, 360, 340), "Pause");
            float y = r.y + 60;
            if (GUI.Button(new Rect(r.x + 30, y, 300, 40), "Weiter", Theme.Accent)) Resume(); y += 52;
            if (GUI.Button(new Rect(r.x + 30, y, 300, 40), "Speichern")) _app.SaveProduction(); y += 52;
            if (GUI.Button(new Rect(r.x + 30, y, 300, 40), "Regiemodus")) { Resume(); _app.EnterDirector(); } y += 52;
            if (GUI.Button(new Rect(r.x + 30, y, 300, 40), "Speichern & Hauptmenü")) { Resume(); _app.SaveProduction(true); _app.EnterMainMenu(); } y += 52;
            if (GUI.Button(new Rect(r.x + 30, y, 300, 40), "Einstellungen")) _settingsOpen = !_settingsOpen;
        }

        void Resume()
        {
            _pauseOpen = false;
            Time.timeScale = 1f;
            if (_app.Mode == AppMode.Play) PMWInput.SetCursorLocked(true);
        }

        // ---- Settings / help / toasts -------------------------------------------------------

        int _settingsTab;

        void DrawSettings()
        {
            var r = Panel(new Rect(W / 2 - 380, 70, 760, H - 140), "Einstellungen");
            if (GUI.Button(new Rect(r.x + 200, r.y + 8, 140, 28), "Allgemein", _settingsTab == 0 ? Theme.TabOn : Theme.Tab)) _settingsTab = 0;
            if (GUI.Button(new Rect(r.x + 344, r.y + 8, 160, 28), "Tastenbelegung", _settingsTab == 1 ? Theme.TabOn : Theme.Tab)) _settingsTab = 1;
            var body = new Rect(r.x + 16, r.y + 48, r.width - 32, r.height - 104);
            if (_settingsTab == 0) DrawGeneralSettings(body);
            else DrawControlsSettings(body);
            if (GUI.Button(new Rect(r.xMax - 136, r.yMax - 46, 120, 34), "Schließen") && !PMWRebinder.IsBusy)
            {
                PMWInput.SaveSettings();
                _settingsOpen = false;
            }
        }

        void DrawGeneralSettings(Rect r)
        {
            float y = r.y;
            GUI.Label(new Rect(r.x, y, 240, 26), $"Maus-Empfindlichkeit: {PMWInput.MouseSensitivity:0.00}");
            PMWInput.MouseSensitivity = GUI.HorizontalSlider(new Rect(r.x + 250, y + 8, 220, 20), PMWInput.MouseSensitivity, 0.02f, 0.5f);
            y += 36;
            GUI.Label(new Rect(r.x, y, 240, 26), $"Gamepad-Empfindlichkeit: {PMWInput.StickSensitivity:0}");
            PMWInput.StickSensitivity = GUI.HorizontalSlider(new Rect(r.x + 250, y + 8, 220, 20), PMWInput.StickSensitivity, 40f, 400f);
            y += 36;
            PMWInput.InvertY = GUI.Toggle(new Rect(r.x, y, 300, 26), PMWInput.InvertY, " Y-Achse invertieren");
            y += 44;
            GUI.Label(new Rect(r.x, y, 400, 26), "Grafikqualität: " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
            y += 30;
            float x = r.x;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (GUI.Button(new Rect(x, y, 110, 30), QualitySettings.names[i])) QualitySettings.SetQualityLevel(i, true);
                x += 114;
                if (x > r.xMax - 110) { x = r.x; y += 34; }
            }
            y += 44;
            GUI.Label(new Rect(r.x, y, r.width, 40), "Einstellungen werden beim Schließen gespeichert (" + System.IO.Path.Combine(Application.persistentDataPath, "pmw_input.json") + ").", Theme.Small);
        }

        void DrawHelp()
        {
            var r = Panel(new Rect(W / 2 - 360, 90, 720, 600), "Steuerung (aktuelle Belegung)");
            GUI.Label(new Rect(r.x + 18, r.y + 48, r.width - 36, r.height - 100),
                "SPIELMODUS\n" +
                $"{K(PMWInput.Move)} laufen · Maus schauen · {K(PMWInput.Sprint)} rennen · {K(PMWInput.Jump)} springen/bremsen\n" +
                $"{K(PMWInput.Interact)} Interaktionsmenü (auf Objekt/Figur/Fahrzeug schauen) · Ziffern 1–9 wählen eine Aktion\n" +
                $"{K(PMWInput.SwitchNext)}/{K(PMWInput.SwitchPrev)} Figur wechseln · {K(PMWInput.NeedsPanel)} Bedürfnisse · {K(PMWInput.Record)} Aufnahme · {K(PMWInput.ToggleDirector)} Regiemodus\n\n" +
                "REGIEMODUS\n" +
                $"Rechte Maustaste + Maus schauen · {K(PMWInput.FlyMove)} fliegen · {K(PMWInput.FlyDown)}/{K(PMWInput.FlyUp)} runter/hoch · {K(PMWInput.FlyFast)} schnell\n" +
                $"Linksklick auswählen · {K(PMWInput.Grab)} greifen · {K(PMWInput.RotateHold)} + Maus drehen · {K(PMWInput.HeightUp)}/{K(PMWInput.HeightDown)} Höhe · {K(PMWInput.DeleteSelection)} löschen · {K(PMWInput.Focus)} fokussieren\n" +
                $"{K(PMWInput.PlayPause)} Play/Pause · {K(PMWInput.Cut)} Schnitt am Cursor · {K(PMWInput.ToStart)} Anfang · {K(PMWInput.Save)} speichern\n\n" +
                "Alle Tasten lassen sich unter Menü → Einstellungen → Tastenbelegung ändern.");
            if (GUI.Button(new Rect(r.xMax - 136, r.yMax - 48, 120, 34), "Schließen")) _helpOpen = false;
        }

        /// <summary>Display string of the first keyboard binding (composite: all parts).</summary>
        static string K(UnityEngine.InputSystem.InputAction a)
        {
            if (a == null) return "?";
            var idx = PMWInput.KeyboardBindingIndices(a);
            if (idx.Count == 0) return "–";
            var b = a.bindings[idx[0]];
            if (b.isPartOfComposite && !(PMWInput.BindingLabel(a, idx[0]).Contains("+")))
            {
                var parts = new List<string>();
                for (int i = 0; i < idx.Count && i < 4; i++) parts.Add(UnityEngine.InputSystem.InputActionRebindingExtensions.GetBindingDisplayString(a, idx[i]));
                return string.Join("", parts);
            }
            return PMWInput.BindingLabel(a, idx[0]);
        }

        void DrawToasts()
        {
            _toasts.RemoveAll(t => t.until < Time.unscaledTime);
            float y = 24;
            foreach (var t in _toasts)
            {
                var rect = new Rect(W / 2 - 300, y, 600, 40);
                GUI.Box(rect, GUIContent.none, Theme.Toast);
                GUI.Label(new Rect(rect.x + 12, rect.y + 8, rect.width - 24, 26), t.text, Theme.ToastText);
                y += 46;
            }
        }

        public static string FormatTime(float s)
        {
            s = Mathf.Max(0f, s);
            int m = (int)(s / 60f);
            return $"{m:00}:{s - m * 60f:00.00}";
        }
    }

    /// <summary>Lazily-built IMGUI styles (dark theme with amber accent).</summary>
    static class Theme
    {
        public static GUIStyle Panel, Row, Header, Title, Sub, Bold, Small, Warn, Accent, Danger, Rec, Prompt, Toast, ToastText, Selected, Bar, BarLabel, Tab, TabOn;
        public static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f);
        static bool s_Built;

        public static void Ensure()
        {
            if (s_Built && Panel != null && Panel.normal.background != null) return;
            s_Built = true;
            var skin = GUI.skin;
            skin.button.fontSize = 15;
            skin.label.fontSize = 15;
            skin.textField.fontSize = 15;
            skin.toggle.fontSize = 15;
            skin.label.normal.textColor = new Color(0.92f, 0.92f, 0.95f);

            Panel = new GUIStyle(skin.box) { normal = { background = Tex(new Color(0.08f, 0.09f, 0.11f, 0.92f)) }, border = new RectOffset(2, 2, 2, 2) };
            Row = new GUIStyle(skin.box) { normal = { background = Tex(new Color(1f, 1f, 1f, 0.05f)) } };
            Selected = new GUIStyle(skin.box) { normal = { background = Tex(new Color(1f, 0.72f, 0.15f, 0.25f)) } };
            Header = new GUIStyle(skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = AccentColor } };
            Title = new GUIStyle(skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            Sub = new GUIStyle(skin.label) { fontSize = 18, normal = { textColor = new Color(0.8f, 0.8f, 0.85f) } };
            Bold = new GUIStyle(skin.label) { fontStyle = FontStyle.Bold, fontSize = 16 };
            Small = new GUIStyle(skin.label) { fontSize = 12, normal = { textColor = new Color(0.75f, 0.75f, 0.8f) } };
            Warn = new GUIStyle(skin.label) { normal = { textColor = new Color(1f, 0.6f, 0.3f) } };
            Accent = new GUIStyle(skin.button) { fontStyle = FontStyle.Bold, normal = { textColor = AccentColor }, hover = { textColor = Color.white } };
            Danger = new GUIStyle(skin.button) { normal = { textColor = new Color(1f, 0.4f, 0.35f) } };
            Rec = new GUIStyle(skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.25f, 0.2f) } };
            Prompt = new GUIStyle(skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white, background = Tex(new Color(0, 0, 0, 0.55f)) } };
            Toast = new GUIStyle(skin.box) { normal = { background = Tex(new Color(0.12f, 0.12f, 0.14f, 0.92f)) } };
            ToastText = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            Bar = new GUIStyle(skin.box) { normal = { background = Tex(Color.white) } };
            BarLabel = new GUIStyle(skin.label) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = false, normal = { textColor = Color.black } };
            Tab = new GUIStyle(skin.button) { fontSize = 13 };
            TabOn = new GUIStyle(skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = AccentColor, background = skin.button.active.background } };
        }

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
