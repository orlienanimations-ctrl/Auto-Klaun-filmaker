using System.Collections.Generic;
using System.Linq;
using PMW.Actors;
using PMW.Core;
using PMW.Gameplay;
using PMW.Life;
using PMW.World;
using UnityEngine;

namespace PMW.App
{
    /// <summary>
    /// Admin Console (F2) and command console (F3): mode switching, cheats, spawning, character editor, world tools.
    /// Everything acts on the one shared world and production.
    /// </summary>
    public sealed partial class PMWUI
    {
        enum AdminTab { Modus, Admin, Spawnen, Charakter, Welt, Befehle }
        bool _adminOpen;
        AdminTab _adminTab;
        Vector2 _adminScroll, _consoleScroll;
        string _consoleLine = "";
        string _spawnFilter = "";
        Actor _editActor;
        string _stateKey = "", _stateValue = "";

        void UpdateAdminToggles()
        {
            if (_app.Mode == AppMode.MainMenu || _app.Mode == AppMode.Export) { if (_adminOpen) CloseAdmin(); return; }
            if (PMWInput.AdminConsole != null && PMWInput.AdminConsole.WasPressedThisFrame() && GUIUtility.keyboardControl == 0)
            {
                if (_adminOpen) CloseAdmin(); else OpenAdmin(AdminTab.Modus);
            }
            if (PMWInput.CommandConsole != null && PMWInput.CommandConsole.WasPressedThisFrame())
            {
                if (_adminOpen && _adminTab == AdminTab.Befehle) CloseAdmin(); else OpenAdmin(AdminTab.Befehle);
            }
        }

        void OpenAdmin(AdminTab tab)
        {
            _adminOpen = true;
            _adminTab = tab;
            PlayerCharacterDriver.Suspended = true;
            PMWInput.SetCursorLocked(false);
            if (_editActor == null) _editActor = _app.Player.Character;
        }

        void CloseAdmin()
        {
            _adminOpen = false;
            GUIUtility.keyboardControl = 0;
            PlayerCharacterDriver.Suspended = false;
            if (_app.Mode == AppMode.Play && !_pauseOpen) PMWInput.SetCursorLocked(true);
        }

        void DrawAdmin()
        {
            var r = Panel(new Rect(W - 560, 70, 540, H - 140), "Admin Console");
            string[] tabs = { "Modus", "Admin", "Spawnen", "Charakter", "Welt", "Befehle" };
            float tx = r.x + 10;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (GUI.Button(new Rect(tx, r.y + 42, 84, 28), tabs[i], _adminTab == (AdminTab)i ? Theme.TabOn : Theme.Tab)) _adminTab = (AdminTab)i;
                tx += 86;
            }
            if (GUI.Button(new Rect(r.xMax - 40, r.y + 6, 30, 28), "x")) { CloseAdmin(); return; }
            var area = new Rect(r.x + 12, r.y + 80, r.width - 24, r.height - 92);
            if (_adminTab == AdminTab.Befehle) { DrawCommandConsole(area); return; }
            GUILayout.BeginArea(area);
            _adminScroll = GUILayout.BeginScrollView(_adminScroll);
            switch (_adminTab)
            {
                case AdminTab.Modus: AdminModeTab(); break;
                case AdminTab.Admin: AdminCheatsTab(); break;
                case AdminTab.Spawnen: AdminSpawnTab(); break;
                case AdminTab.Charakter: AdminCharacterTab(); break;
                case AdminTab.Welt: AdminWorldTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ---- Modus -------------------------------------------------------------------------------

        void AdminModeTab()
        {
            GUILayout.Label("Aktuell: " + (_app.Mode == AppMode.Play ? "Spielmodus" : "Film-Editor (Regie)"), Theme.Bold);
            if (GUILayout.Button("Spielmodus (normal spielen)", Theme.Accent, GUILayout.Height(34))) { CloseAdmin(); _app.EnterPlay(); }
            if (GUILayout.Button("Film-Editor öffnen", GUILayout.Height(34))) { CloseAdmin(); _app.EnterDirector(); }
            if (_app.Mode == AppMode.Play && GUILayout.Button(_app.Recorder.IsRecording ? "Aufnahme stoppen" : "Aufnahme starten", GUILayout.Height(34))) { _app.ToggleRecording(); }
            if (GUILayout.Button("Charakter-Editor", GUILayout.Height(30))) _adminTab = AdminTab.Charakter;
            GUILayout.Space(8);
            if (GUILayout.Button("Speichern")) _app.SaveProduction();
            if (GUILayout.Button("Speichern & Hauptmenü")) { CloseAdmin(); _app.SaveProduction(true); _app.EnterMainMenu(); }
            GUILayout.Space(8);
            GUILayout.Label($"Admin Console: {K(PMWInput.AdminConsole)} · Befehle: {K(PMWInput.CommandConsole)} · Spiel ↔ Regie: {K(PMWInput.ToggleDirector)}", Theme.Small);
        }

        // ---- Admin / Cheats ---------------------------------------------------------------------

        void AdminCheatsTab()
        {
            var c = _app.Player.Character;
            var m = c != null ? c.Motor : null;
            GUILayout.Label("Gesteuerte Figur: " + (c != null ? c.Label : "–"), Theme.Bold);
            if (m != null)
            {
                bool fly = GUILayout.Toggle(m.Flying, $" Flugmodus (hoch: {K(PMWInput.Jump)}, runter: {K(PMWInput.FlyDescend)})");
                if (fly != m.Flying) AdminCommands.SetFly(fly);
                GUILayout.Label($"Geschwindigkeit × {m.SpeedMultiplier:0.0}", Theme.Small);
                m.SpeedMultiplier = Mathf.Round(GUILayout.HorizontalSlider(m.SpeedMultiplier, 0.25f, 10f) * 4f) / 4f;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Normal")) m.SpeedMultiplier = 1f;
                if (GUILayout.Button("× 3")) m.SpeedMultiplier = 3f;
                if (GUILayout.Button("× 8")) m.SpeedMultiplier = 8f;
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Bedürfnisse auffüllen")) Notify.Show(AdminCommands.FillNeeds(c));
                if (GUILayout.Button("Zum Startpunkt teleportieren")) Notify.Show(PMWCommands.Execute("tp spawn"));
            }
            GUILayout.Space(10);
            GUILayout.Label($"Uhrzeit: {_app.Environment.Hour:00.0} h", Theme.Bold);
            float h = GUILayout.HorizontalSlider(_app.Environment.Hour, 0f, 24f);
            if (!Mathf.Approximately(h, _app.Environment.Hour)) _app.Environment.SetHour(h);
            GUILayout.Label($"Spielgeschwindigkeit: {Time.timeScale:0.00}", Theme.Small);
            GUILayout.BeginHorizontal();
            foreach (var ts in new[] { 0.25f, 0.5f, 1f, 2f, 3f })
                if (GUILayout.Button(ts.ToString("0.##"), Mathf.Approximately(Time.timeScale, ts) ? Theme.TabOn : GUI.skin.button)) Time.timeScale = ts;
            GUILayout.EndHorizontal();
            bool ai = GUILayout.Toggle(_app.Life.Running, " Lebenssimulation läuft (NPC-Entscheidungen, Bedürfnisse)");
            if (ai != _app.Life.Running) _app.Life.Running = ai;
        }

        // ---- Spawnen -------------------------------------------------------------------------

        void AdminSpawnTab()
        {
            GUILayout.Label("Erscheint vor der Kamera. Suche:", Theme.Small);
            _spawnFilter = GUILayout.TextField(_spawnFilter ?? "", 40);
            string f = (_spawnFilter ?? "").ToLowerInvariant();
            var cat = _app.Settings.Actors;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Nächstes entfernen", Theme.Danger)) Notify.Show(AdminCommands.RemoveNearest());
            if (GUILayout.Button("Alle Admin-Spawns entfernen", Theme.Danger)) Notify.Show(AdminCommands.RemoveAllSpawned());
            GUILayout.EndHorizontal();
            if (cat == null) { GUILayout.Label("Kein Actor-Katalog.", Theme.Warn); return; }
            SpawnList("Figuren", cat.Characters.Where(x => x != null && Match(x.Label, f)).Select(x => (x.Label, x.Id)), id => AdminCommands.SpawnCharacter(id));
            SpawnList("Fahrzeuge", cat.Vehicles.Where(x => x != null && Match(x.Label, f)).Select(x => (x.Label, x.Id)), AdminCommands.SpawnVehicle);
            SpawnList("Tiere", cat.Animals.Where(x => x != null && Match(x.Label, f)).Select(x => (x.Label, x.Id)), id => AdminCommands.SpawnAnimal(id));
            if (_app.Settings.Props != null)
                SpawnList("Requisiten", _app.Settings.Props.Props.Where(x => x != null && Match(x.Label, f)).Take(60).Select(x => (x.Label, x.Id)), AdminCommands.SpawnProp);
        }

        static bool Match(string label, string filter) => string.IsNullOrEmpty(filter) || (label ?? "").ToLowerInvariant().Contains(filter);

        void SpawnList(string title, IEnumerable<(string label, string id)> items, System.Func<string, string> spawn)
        {
            var list = items.ToList();
            GUILayout.Space(6);
            GUILayout.Label($"{title} ({list.Count})", Theme.Bold);
            if (list.Count == 0) { GUILayout.Label("– keine (Control Center → Content Manager) –", Theme.Small); return; }
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var (label, id) in list)
            {
                if (GUILayout.Button("+ " + label, GUILayout.Width(160))) Notify.Show(spawn(id));
                if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
        }

        // ---- Charakter-Editor ---------------------------------------------------------------

        void AdminCharacterTab()
        {
            GUILayout.Label("Figur wählen", Theme.Bold);
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var a in ActorRegistry.All.Where(x => x != null && x.IsLiving).OrderBy(x => x.Kind).ThenBy(x => x.Label))
            {
                string tag = a == _app.Player.Character ? " (Spieler)" : a.Kind == ActorKind.Animal ? " (Tier)" : "";
                if (GUILayout.Button(a.Label + tag, _editActor == a ? Theme.TabOn : Theme.Tab, GUILayout.Width(160))) _editActor = a;
                if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
            var e = _editActor;
            if (e == null) return;

            GUILayout.Space(8);
            GUILayout.Label(e.Label, Theme.Header);
            e.DisplayName = GUILayout.TextField(e.DisplayName ?? "", 40);
            var life = e.GetComponent<CharacterLife>();
            GUILayout.Label("Steuerung: " + (e.Driver != null ? e.Driver.Name : "–") + (life != null && !string.IsNullOrEmpty(life.CurrentActivity) ? " · " + life.CurrentActivity : ""), Theme.Small);
            if (e.Kind == ActorKind.Character && e != _app.Player.Character && _app.Mode == AppMode.Play && GUILayout.Button("Diese Figur steuern", Theme.Accent))
            { _app.Player.TakeControl(e); }

            if (e.Motor != null)
            {
                GUILayout.Label($"Gehen {e.Motor.WalkSpeed:0.0} m/s · Rennen {e.Motor.RunSpeed:0.0} m/s", Theme.Small);
                e.Motor.WalkSpeed = Mathf.Round(GUILayout.HorizontalSlider(e.Motor.WalkSpeed, 0.5f, 5f) * 10f) / 10f;
                e.Motor.RunSpeed = Mathf.Round(GUILayout.HorizontalSlider(e.Motor.RunSpeed, 1f, 12f) * 10f) / 10f;
            }

            if (e.Kind == ActorKind.Character && _app.Settings.Actors != null)
            {
                GUILayout.Space(6);
                GUILayout.Label("Aussehen (Modell)", Theme.Bold);
                col = 0;
                GUILayout.BeginHorizontal();
                foreach (var def in _app.Settings.Actors.Characters.Where(x => x != null))
                {
                    if (GUILayout.Button(def.Label, e.DefinitionId == def.Id ? Theme.TabOn : Theme.Tab, GUILayout.Width(160)))
                        ActorFactory.ReplaceCharacterModel(e, def);
                    if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                }
                GUILayout.EndHorizontal();

                var look = e.GetComponent<CharacterAppearance>();
                if (look != null && look.Definition != null)
                {
                    GUILayout.Label("Kleidung & Zubehör", Theme.Bold);
                    if (look.Definition.Attachments.Count == 0) GUILayout.Label("Keine Zubehörteile in der Charakter-Definition (Control Center → Charaktere).", Theme.Small);
                    foreach (var att in look.Definition.Attachments)
                    {
                        if (att == null) continue;
                        bool on = look.IsOn(att.Name);
                        bool nv = GUILayout.Toggle(on, " " + att.Name);
                        if (nv != on) look.Toggle(att.Name, nv);
                    }
                }
            }

            InspectLife(e);
            var st = e.GetComponent<ObjectState>();
            if (st != null) GUILayout.Label("Inventar: " + string.Join(", ", st.GetList(GiveItemStep.InventoryKey)), Theme.Small);
        }

        // ---- Welt ---------------------------------------------------------------------------

        void AdminWorldTab()
        {
            GUILayout.Label("Wetter & Look", Theme.Bold);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Klar")) _app.Environment.SetWeather(-1);
            for (int i = 0; i < _app.Environment.Weathers.Count; i++) if (GUILayout.Button(_app.Environment.WeatherName(i))) _app.Environment.SetWeather(i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < _app.Environment.Looks.Count; i++) if (GUILayout.Button(_app.Environment.LookName(i))) _app.Environment.SetLook(i);
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Innenräume", Theme.Bold);
            if (_app.Interiors.Known.Count == 0) GUILayout.Label("Keine Innenräume (Control Center → Gebäude & Innenräume).", Theme.Small);
            foreach (var d in _app.Interiors.Known)
                if (d != null && GUILayout.Button("Betreten: " + d.Label)) Notify.Show(PMWCommands.Execute("interior " + d.Id));

            GUILayout.Space(8);
            var near = AdminCommands.NearestState();
            GUILayout.Label("Objektzustände (nächstes Objekt in 4 m)", Theme.Bold);
            if (near == null) GUILayout.Label("Kein Objekt mit Zuständen in der Nähe.", Theme.Small);
            else
            {
                GUILayout.Label(near.name, Theme.Small);
                foreach (var kv in near.Values.ToList())
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(kv.Key, GUILayout.Width(120));
                    string v = GUILayout.TextField(kv.Value ?? "", 200);
                    GUILayout.EndHorizontal();
                    if (v != kv.Value) near.Set(kv.Key, v);
                }
                GUILayout.BeginHorizontal();
                _stateKey = GUILayout.TextField(_stateKey, 40, GUILayout.Width(120));
                _stateValue = GUILayout.TextField(_stateValue, 200);
                if (GUILayout.Button("Setzen", GUILayout.Width(80)) && !string.IsNullOrEmpty(_stateKey)) near.Set(_stateKey, _stateValue);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("Interaktion zuweisen (angeschautes / nächstes Objekt)", Theme.Bold);
            var so = NearestSmartTarget();
            if (_app.Settings.Interactions.Count == 0) GUILayout.Label("Keine Interaktionen in PMWSettings → Interactions (Control Center → Interaktions-Editor).", Theme.Small);
            else if (so == null) GUILayout.Label("Kein Objekt in 4 m.", Theme.Small);
            else
            {
                GUILayout.Label("Ziel: " + so.name, Theme.Small);
                foreach (var def in _app.Settings.Interactions.Where(x => x != null))
                {
                    var smart = so.GetComponent<SmartObject>();
                    bool has = smart != null && smart.Interactions.Contains(def);
                    if (GUILayout.Button((has ? "[x] " : "+ ") + def.Label))
                    {
                        if (smart == null) smart = InteractionTemplates.EnsureSmartObject(so, SlotLayout.Front, 0.5f, so.name);
                        if (!has) smart.Interactions.Add(def);
                        Notify.Show(def.Label + " → " + so.name + " (nur für diese Sitzung; dauerhaft im Control Center)");
                    }
                }
            }
            GUILayout.Space(8);
            GUILayout.Label("Requisiten platzieren/verschieben: im Film-Editor (Regie) → Requisiten.", Theme.Small);
        }

        GameObject NearestSmartTarget()
        {
            var c = _app.Player.Character;
            Vector3 from = c != null ? c.transform.position : _app.Rig.transform.position;
            GameObject best = null;
            float bestD = 16f;
            foreach (var col in Physics.OverlapSphere(from, 4f))
            {
                if (c != null && col.transform.IsChildOf(c.transform)) continue;
                if (col.GetComponentInParent<Actor>() != null) continue;
                float d = (col.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = col.GetComponentInParent<SmartObject>() != null ? col.GetComponentInParent<SmartObject>().gameObject : col.gameObject; }
            }
            return best;
        }

        // ---- Befehle --------------------------------------------------------------------------

        void DrawCommandConsole(Rect r)
        {
            var log = PMWCommands.Log;
            var view = new Rect(r.x, r.y, r.width, r.height - 44);
            var content = new Rect(0, 0, view.width - 20, Mathf.Max(view.height, log.Count * 20 + 10));
            GUI.Box(view, GUIContent.none, Theme.Row);
            _consoleScroll = GUI.BeginScrollView(view, _consoleScroll, content);
            for (int i = 0; i < log.Count; i++) GUI.Label(new Rect(6, i * 20, content.width, 20), log[i], Theme.Small);
            GUI.EndScrollView();
            GUI.SetNextControlName("pmw_console");
            _consoleLine = GUI.TextField(new Rect(r.x, r.yMax - 36, r.width - 110, 32), _consoleLine ?? "", 200);
            bool submit = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "pmw_console";
            if (GUI.Button(new Rect(r.xMax - 104, r.yMax - 36, 104, 32), "Ausführen", Theme.Accent) || submit)
            {
                PMWCommands.Execute(_consoleLine);
                _consoleLine = "";
                _consoleScroll.y = float.MaxValue;
                if (submit) Event.current.Use();
            }
            if (log.Count == 0) PMWCommands.AddLog("Tippe help für alle Befehle. Beispiele: spawn polizist 3 · fly an · speed 5 · time 22 · list tiere");
            GUI.FocusControl("pmw_console");
        }

        // ---- Interaction prompts (text input / choice) --------------------------------------------

        bool _promptCursor;

        void DrawInteractionPrompts()
        {
            bool open = InteractionPrompt.IsOpen;
            if (open && !_promptCursor) { _promptCursor = true; PMWInput.SetCursorLocked(false); }
            if (!open && _promptCursor) { _promptCursor = false; if (_app.Mode == AppMode.Play && !_adminOpen && !_pauseOpen) PMWInput.SetCursorLocked(true); }
            if (!open) return;

            var tr = InteractionPrompt.Text;
            if (tr != null && !tr.Done)
            {
                var r = Panel(new Rect(W / 2 - 300, H / 2 - 120, 600, 240), tr.Prompt);
                GUI.SetNextControlName("pmw_textprompt");
                tr.Text = GUI.TextArea(new Rect(r.x + 16, r.y + 48, r.width - 32, 120), tr.Text ?? "", tr.MaxLength);
                GUI.FocusControl("pmw_textprompt");
                if (GUI.Button(new Rect(r.xMax - 280, r.yMax - 46, 130, 34), "Abbrechen")) { tr.Cancelled = true; tr.Done = true; }
                if (GUI.Button(new Rect(r.xMax - 142, r.yMax - 46, 126, 34), "Fertig", Theme.Accent)) tr.Done = true;
                return;
            }
            var cr = InteractionPrompt.Choice;
            if (cr != null && !cr.Done)
            {
                var r = Panel(new Rect(W / 2 - 220, H / 2 - 40, 440, 70 + cr.Options.Count * 44), cr.Prompt);
                float y = r.y + 46;
                for (int i = 0; i < cr.Options.Count; i++)
                {
                    if (GUI.Button(new Rect(r.x + 14, y, r.width - 28, 38), $"{i + 1}.  {cr.Options[i]}")) { cr.Selected = i; cr.Done = true; }
                    y += 44;
                }
                if (GUI.Button(new Rect(r.x + 14, y, r.width - 28, 30), "Abbrechen")) { cr.Cancelled = true; cr.Done = true; }
                var ev = Event.current;
                if (ev.type == EventType.KeyDown && ev.keyCode >= KeyCode.Alpha1 && ev.keyCode <= KeyCode.Alpha9)
                {
                    int idx = ev.keyCode - KeyCode.Alpha1;
                    if (idx < cr.Options.Count) { cr.Selected = idx; cr.Done = true; ev.Use(); }
                }
            }
        }
    }
}
