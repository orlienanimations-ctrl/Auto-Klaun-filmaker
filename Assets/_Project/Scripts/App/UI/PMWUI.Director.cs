using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Film;
using PMW.Media;
using PMW.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PMW.App
{
    public sealed partial class PMWUI
    {
        enum DirTab { Cast, Cameras, Props, Takes, Audio, Environment, Missions }
        DirTab _tab = DirTab.Cast;
        Vector2 _leftScroll, _rightScroll;
        string _propCategory;
        bool _exportOpen;

        const float TopH = 56f;
        const float LeftW = 330f;
        const float RightW = 330f;
        float TimelineH => 230f;

        void DrawDirector()
        {
            HandleDirectorShortcuts();
            DrawTopBar();
            DrawLeftPanel();
            DrawInspector();
            DrawTimeline(new Rect(0, H - TimelineH, W, TimelineH));
            if (_exportOpen) DrawExportDialog();

            var fade = _app.Sequence.CameraOnAir ? _app.Sequence.FadeAlpha : 0f;
            if (fade > 0.001f)
            {
                var c = GUI.color;
                GUI.color = new Color(0, 0, 0, fade);
                GUI.DrawTexture(new Rect(LeftW, TopH, W - LeftW - RightW, H - TopH - TimelineH), Texture2D.whiteTexture);
                GUI.color = c;
            }
            if (_app.Tools.Grabbing)
                GUI.Label(new Rect(W / 2 - 250, TopH + 12, 500, 36), "Verschieben: Maus bewegen · Klick/G/Enter = absetzen · R halten = drehen", Theme.Prompt);
        }

        void HandleDirectorShortcuts()
        {
            if (PMWInput.KeyboardBlockedByUI) return;
            if (PMWInput.KeyPressed(Key.Space)) _app.Sequence.TogglePlay();
            if (PMWInput.KeyPressed(Key.Home)) _app.Sequence.Seek(0f);
            if (PMWInput.KeyPressed(Key.K)) CutAtCursor();
            if (PMWInput.Ctrl && PMWInput.KeyPressed(Key.S)) _app.SaveProduction();
            if (PMWInput.KeyPressed(Key.F1)) _helpOpen = !_helpOpen;
        }

        void CutAtCursor()
        {
            var cam = _app.Tools.SelectedCamera;
            if (cam == null) { Notify.Show("Zuerst eine Kamera auswählen."); return; }
            _app.Production.Sequence.InsertCut(_app.Sequence.Time, cam.Id);
            EventBus.Publish(new ShotsChangedEvent { ShotCount = _app.Production.Sequence.Shots.Count });
        }

        void DrawTopBar()
        {
            var r = Panel(new Rect(0, 0, W, TopH));
            float x = 12, y = 11, h = 34;
            GUI.Label(new Rect(x, y + 4, 230, 28), (_app.Production != null ? _app.Production.Name : ""), Theme.Bold); x += 236;
            if (GUI.Button(new Rect(x, y, 110, h), "Spielen")) _app.EnterPlay(); x += 116;
            if (GUI.Button(new Rect(x, y, 100, h), "Speichern")) _app.SaveProduction(); x += 106;
            if (GUI.Button(new Rect(x, y, 110, h), "Hauptmenü")) { _app.SaveProduction(true); _app.EnterMainMenu(); } x += 130;

            var seq = _app.Sequence;
            if (GUI.Button(new Rect(x, y, 44, h), "|<")) seq.Seek(0f); x += 48;
            if (GUI.Button(new Rect(x, y, 64, h), seq.IsPlaying ? "||" : ">", Theme.Accent)) seq.TogglePlay(); x += 68;
            GUI.Label(new Rect(x, y + 6, 190, 26), FormatTime(seq.Time) + " / " + FormatTime(seq.Duration), Theme.Bold); x += 190;

            seq.CameraOnAir = GUI.Toggle(new Rect(x, y + 6, 180, 26), seq.CameraOnAir, " Filmkamera-Ansicht"); x += 186;
            seq.Loop = GUI.Toggle(new Rect(x, y + 6, 90, 26), seq.Loop, " Schleife"); x += 96;
            if (GUI.Button(new Rect(x, y, 120, h), "Auto-Regie", Theme.Accent)) _app.AutoDirectAll(); x += 126;
            if (GUI.Button(new Rect(x, y, 110, h), "Export …", Theme.Accent)) _exportOpen = !_exportOpen; x += 116;
            if (GUI.Button(new Rect(W - 54, y, 42, h), "?")) _helpOpen = !_helpOpen;
        }

        // ---- Left panel: libraries ---------------------------------------------------------

        void DrawLeftPanel()
        {
            var r = Panel(new Rect(0, TopH, LeftW, H - TopH - TimelineH));
            string[] names = { "Besetzung", "Kameras", "Requisiten", "Takes", "Audio", "Umgebung", "Missionen" };
            float tx = r.x + 6, ty = r.y + 6;
            for (int i = 0; i < names.Length; i++)
            {
                if (GUI.Button(new Rect(tx, ty, 104, 28), names[i], _tab == (DirTab)i ? Theme.TabOn : Theme.Tab)) _tab = (DirTab)i;
                tx += 106;
                if (tx > r.xMax - 100) { tx = r.x + 6; ty += 30; }
            }
            var area = new Rect(r.x + 6, ty + 36, r.width - 12, r.yMax - ty - 42);
            GUILayout.BeginArea(area);
            _leftScroll = GUILayout.BeginScrollView(_leftScroll);
            switch (_tab)
            {
                case DirTab.Cast: TabCast(); break;
                case DirTab.Cameras: TabCameras(); break;
                case DirTab.Props: TabProps(); break;
                case DirTab.Takes: TabTakes(); break;
                case DirTab.Audio: TabAudio(); break;
                case DirTab.Environment: TabEnvironment(); break;
                case DirTab.Missions: TabMissions(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void TabCast()
        {
            GUILayout.Label("Figuren & Fahrzeuge in der Szene", Theme.Bold);
            foreach (var a in ActorRegistry.All)
            {
                if (a == null) continue;
                bool sel = _app.Tools.SelectedActor == a;
                string tag = a.Id == _app.Production.PlayerActorId ? " (Spieler)" : AppController.IsExtra(a) ? " (Statist)" : "";
                if (GUILayout.Button((a.Kind == ActorKind.Vehicle ? "[Fz] " : "") + a.Label + tag, sel ? Theme.TabOn : GUI.skin.button))
                {
                    _app.Tools.Select(a);
                    _app.Fly.Focus(a.transform.position + Vector3.up);
                }
            }
            var cat = _app.Settings.Actors;
            if (cat == null) return;
            GUILayout.Space(10);
            GUILayout.Label("Figur hinzufügen", Theme.Bold);
            foreach (var c in cat.Characters)
                if (c != null && _app.Missions.IsUnlocked(c.RequiredUnlock) && GUILayout.Button("+ " + c.Label))
                    _app.Tools.Select(_app.AddCharacter(c));
            GUILayout.Space(10);
            GUILayout.Label("Fahrzeug hinzufügen", Theme.Bold);
            foreach (var v in cat.Vehicles)
                if (v != null && _app.Missions.IsUnlocked(v.RequiredUnlock) && GUILayout.Button("+ " + v.Label))
                    _app.Tools.Select(_app.AddVehicle(v));
        }

        void TabCameras()
        {
            if (GUILayout.Button("+ Neue Kamera aus aktueller Ansicht", Theme.Accent))
            {
                var cam = _app.FilmCameras.Create(_app.Fly.Pose, 35f);
                _app.Tools.Select(cam);
            }
            GUILayout.Space(6);
            foreach (var c in _app.FilmCameras.Cameras)
            {
                bool sel = _app.Tools.SelectedCamera == c;
                if (GUILayout.Button("Kam: " + c.Label + $"  ({c.Data.FocalLength:0} mm)", sel ? Theme.TabOn : GUI.skin.button))
                    _app.Tools.Select(c);
            }
            GUILayout.Space(8);
            GUILayout.Label("Tipp: Kamera wählen und [K] drücken = Schnitt am Zeitcursor.", Theme.Small);
        }

        void TabProps()
        {
            var cat = _app.Settings.Props;
            if (cat == null || cat.Props.Count == 0) { GUILayout.Label("Kein Prop-Katalog. (Setup Wizard → Requisiten)", Theme.Warn); return; }
            var cats = new List<string>();
            foreach (var p in cat.Props) if (p != null && !cats.Contains(p.Category)) cats.Add(p.Category);
            if (_propCategory == null || !cats.Contains(_propCategory)) _propCategory = cats.Count > 0 ? cats[0] : null;
            GUILayout.BeginHorizontal();
            int col = 0;
            foreach (var c in cats)
            {
                if (GUILayout.Button(c, _propCategory == c ? Theme.TabOn : Theme.Tab)) _propCategory = c;
                if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            foreach (var p in cat.Props)
            {
                if (p == null || p.Category != _propCategory) continue;
                bool locked = !_app.Missions.IsUnlocked(p.RequiredUnlock);
                GUI.enabled = !locked;
                if (GUILayout.Button((locked ? "[gesperrt] " : "+ ") + p.Label))
                {
                    var placed = _app.Props.Spawn(p, _app.PointInView(), Quaternion.Euler(0f, _app.Rig.transform.eulerAngles.y + 180f, 0f));
                    if (placed != null) { _app.Tools.Select(placed); _app.Tools.StartGrab(); }
                }
                GUI.enabled = true;
            }
            GUILayout.Space(8);
            GUILayout.Label($"Platziert: {_app.Props.Props.Count}", Theme.Small);
        }

        void TabTakes()
        {
            var seq = _app.Production.Sequence;
            GUILayout.Label("Aufnahmen dieser Produktion", Theme.Bold);
            foreach (var id in _app.Takes.ListIds())
            {
                var take = _app.Takes.Get(id);
                if (take == null) continue;
                int used = seq.Clips.FindAll(c => c.TakeId == id).Count;
                GUILayout.BeginVertical(Theme.Row);
                GUILayout.Label($"{take.Name}  ·  {take.Duration:0.0}s  ·  {take.Tracks.Count} Akteure" + (used > 0 ? $"  ·  {used}x im Schnitt" : ""));
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("An Cursor einfügen"))
                {
                    TakeLibraryEnsure(take);
                    _app.Sequence.AddTake(take, _app.Sequence.Time);
                    _app.Sequence.Seek(_app.Sequence.Time);
                }
                if (used == 0 && GUILayout.Button("Löschen", Theme.Danger)) _app.Takes.Delete(id);
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.Space(10);
            GUILayout.Label("Neue Takes: im Spielmodus [R] drücken, oder eine Figur auswählen und im Inspektor 'Ebene aufnehmen'.", Theme.Small);
        }

        static void TakeLibraryEnsure(PMW.Recording.Take t) => PMW.Recording.TakeLibrary.EnsureActorsExist(t);

        void TabAudio()
        {
            var lib = _app.Settings.Audio;
            if (lib == null || lib.Entries.Count == 0) { GUILayout.Label("Keine Audio Library. (Setup Wizard → Audio)", Theme.Warn); return; }
            var speaker = _app.Tools.SelectedActor;
            GUILayout.Label(speaker != null ? "Sprecher für Dialog: " + speaker.Label : "Tipp: Figur auswählen = Sprecher für Dialogzeilen.", Theme.Small);
            foreach (AudioCategory cat in System.Enum.GetValues(typeof(AudioCategory)))
            {
                bool header = false;
                foreach (var e in lib.OfCategory(cat))
                {
                    if (!header) { GUILayout.Space(6); GUILayout.Label(CategoryName(cat), Theme.Bold); header = true; }
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button(">", GUILayout.Width(34))) _app.Audio.PlayCue(e.Id, 0f, 1f);
                    if (GUILayout.Button("+ " + e.Label))
                    {
                        _app.Production.Sequence.Cues.Add(new AudioCue
                        {
                            Id = PMWId.New("cue"),
                            ClipId = e.Id,
                            Start = _app.Sequence.Time,
                            Duration = e.Clip != null ? e.Clip.length : 1f,
                            Volume = 1f,
                            SpeakerActorId = cat == AudioCategory.Dialogue && speaker != null ? speaker.Id : null
                        });
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (GUILayout.Button("Vorschau stoppen")) _app.Audio.StopAllCues();
        }

        static string CategoryName(AudioCategory c) =>
            c == AudioCategory.Music ? "Musik" : c == AudioCategory.Dialogue ? "Dialog" : c == AudioCategory.Ambience ? "Atmosphäre" : "Effekte";

        void TabEnvironment()
        {
            var env = _app.Environment;
            GUILayout.Label($"Tageszeit: {Mathf.FloorToInt(env.Hour):00}:{Mathf.FloorToInt(env.Hour % 1f * 60f):00}", Theme.Bold);
            float h = GUILayout.HorizontalSlider(env.Hour, 0f, 24f);
            if (!Mathf.Approximately(h, env.Hour)) env.SetHour(h);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Morgen")) env.SetHour(7.5f);
            if (GUILayout.Button("Mittag")) env.SetHour(13f);
            if (GUILayout.Button("Abend")) env.SetHour(19f);
            if (GUILayout.Button("Nacht")) env.SetHour(23f);
            GUILayout.EndHorizontal();
            if (env.Sun == null) GUILayout.Label("Kein Directional Light gefunden.", Theme.Warn);

            GUILayout.Space(10);
            GUILayout.Label("Look", Theme.Bold);
            if (env.Looks.Count == 0) GUILayout.Label("Keine Looks angelegt (Environment Controller → Looks).", Theme.Small);
            for (int i = 0; i < env.Looks.Count; i++)
                if (GUILayout.Button(env.LookName(i), env.LookIndex == i ? Theme.TabOn : GUI.skin.button)) env.SetLook(i);

            GUILayout.Space(10);
            GUILayout.Label("Wetter", Theme.Bold);
            if (GUILayout.Button("Klar", env.WeatherIndex < 0 ? Theme.TabOn : GUI.skin.button)) env.SetWeather(-1);
            for (int i = 0; i < env.Weathers.Count; i++)
                if (GUILayout.Button(env.WeatherName(i), env.WeatherIndex == i ? Theme.TabOn : GUI.skin.button)) env.SetWeather(i);
        }

        void TabMissions()
        {
            var ms = _app.Missions;
            if (ms.Missions.Count == 0) { GUILayout.Label("Keine Missionen angelegt.", Theme.Small); return; }
            foreach (var m in ms.Missions)
            {
                if (m == null) continue;
                string state = ms.IsCompleted(m.Id) ? "[OK] " : ms.Active == m ? "> " : "   ";
                GUILayout.BeginVertical(Theme.Row);
                GUILayout.Label(state + m.Title, Theme.Bold);
                if (!string.IsNullOrEmpty(m.Description)) GUILayout.Label(m.Description, Theme.Small);
                if (ms.Active != m && GUILayout.Button("Starten")) ms.Start(m);
                GUILayout.EndVertical();
            }
            GUILayout.Label("Freigeschaltet: " + (ms.Progress.Unlocks.Count > 0 ? string.Join(", ", ms.Progress.Unlocks) : "–"), Theme.Small);
        }

        // ---- Right panel: inspector ---------------------------------------------------------

        void DrawInspector()
        {
            var r = Panel(new Rect(W - RightW, TopH, RightW, H - TopH - TimelineH), "Inspektor");
            GUILayout.BeginArea(new Rect(r.x + 10, r.y + 44, r.width - 20, r.height - 52));
            _rightScroll = GUILayout.BeginScrollView(_rightScroll);
            var tools = _app.Tools;
            switch (tools.Kind)
            {
                case SelectionKind.Actor: InspectActor(tools.SelectedActor); break;
                case SelectionKind.Camera: InspectCamera(tools.SelectedCamera); break;
                case SelectionKind.Prop: InspectProp(tools.SelectedProp); break;
                default:
                    GUILayout.Label("Nichts ausgewählt.\n\nKlicke in der Szene auf eine Figur, ein Fahrzeug, eine Requisite oder eine Kamera.", Theme.Small);
                    InspectTimelineSelection();
                    break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void TransformButtons(Transform t)
        {
            GUILayout.Label($"Position: {t.position.x:0.0}, {t.position.y:0.0}, {t.position.z:0.0}", Theme.Small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Greifen (G)")) _app.Tools.StartGrab();
            if (GUILayout.Button("-45°")) t.Rotate(0f, -45f, 0f, Space.World);
            if (GUILayout.Button("+45°")) t.Rotate(0f, 45f, 0f, Space.World);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Auf Boden")) t.position = AppController.GroundSnap(t.position);
            if (GUILayout.Button("Fokus (F)")) _app.Fly.Focus(t.position + Vector3.up);
            GUILayout.EndHorizontal();
        }

        void InspectActor(Actor a)
        {
            if (a == null) return;
            GUILayout.Label(a.Label, Theme.Header);
            GUILayout.Label($"{(a.Kind == ActorKind.Vehicle ? "Fahrzeug" : "Figur")} · Id: {a.Id}\nSteuerung: {(a.Driver != null ? a.Driver.Name : "–")}", Theme.Small);
            a.DisplayName = GUILayout.TextField(a.DisplayName ?? "", 40);
            TransformButtons(a.transform);
            GUILayout.Space(8);
            if (a.Kind == ActorKind.Character)
            {
                if (GUILayout.Button("Ebene aufnehmen mit dieser Figur", Theme.Accent)) _app.StartLayeredRecording(a);
                GUILayout.Label("Die bestehende Szene läuft ab Zeitcursor ab, du spielst diese Figur dazu.", Theme.Small);
                if (a.Id != _app.Production.PlayerActorId && GUILayout.Button("Als Spielfigur festlegen")) _app.SetPlayerActor(a);
            }
            var cam = FindLastCamera();
            if (cam != null)
            {
                GUILayout.Space(8);
                GUILayout.Label("Kamera '" + cam.Label + "':", Theme.Small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("folgt Figur")) cam.SetFollow(a);
                if (GUILayout.Button("schaut auf Figur")) cam.SetLookAt(a);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8);
            if (GUILayout.Button("Löschen (Entf)", Theme.Danger)) _app.Tools.RequestDelete();
        }

        FilmCamera _lastCamera;
        FilmCamera FindLastCamera() => _lastCamera != null ? _lastCamera : null;

        void InspectCamera(FilmCamera c)
        {
            if (c == null) return;
            _lastCamera = c;
            var d = c.Data;
            GUILayout.Label(c.Label, Theme.Header);
            d.Name = GUILayout.TextField(d.Name ?? "", 40);
            GUILayout.Label($"Brennweite: {d.FocalLength:0} mm", Theme.Small);
            d.FocalLength = Mathf.Round(GUILayout.HorizontalSlider(d.FocalLength, 12f, 200f));
            GUILayout.BeginHorizontal();
            foreach (var f in new[] { 18f, 24f, 35f, 50f, 85f, 135f })
                if (GUILayout.Button(f.ToString("0"))) d.FocalLength = f;
            GUILayout.EndHorizontal();
            GUILayout.Label($"Handkamera: {d.Handheld:0.0}", Theme.Small);
            d.Handheld = GUILayout.HorizontalSlider(d.Handheld, 0f, 3f);

            GUILayout.Space(6);
            GUILayout.Label("Folgt: " + ActorName(d.FollowActorId) + "   Schaut auf: " + ActorName(d.LookAtActorId), Theme.Small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Folgen lösen")) c.SetFollow(null);
            if (GUILayout.Button("Blick lösen")) c.SetLookAt(null);
            GUILayout.EndHorizontal();
            GUILayout.Label("Figur wählen → im Inspektor 'folgt/schaut auf' klicken.", Theme.Small);

            GUILayout.Space(6);
            if (GUILayout.Button("Kamera auf aktuelle Ansicht setzen"))
            {
                var p = _app.Fly.Pose;
                c.transform.SetPositionAndRotation(p.Position, p.Rotation);
                c.SyncFromTransform();
            }
            if (GUILayout.Button("Ansicht zur Kamera springen"))
                _app.Fly.SetPose(c.transform.position, c.transform.rotation);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Fahrt-Ende = Ansicht")) c.SetDollyEndFromPose(_app.Fly.Pose);
            if (d.HasDollyEnd && GUILayout.Button("Fahrt löschen")) d.HasDollyEnd = false;
            GUILayout.EndHorizontal();
            if (d.HasDollyEnd) GUILayout.Label("Kamerafahrt aktiv, wenn im Shot 'Fahrt' eingeschaltet ist.", Theme.Small);

            GUILayout.Space(6);
            if (GUILayout.Button("Schnitt am Cursor (K)", Theme.Accent)) CutAtCursor();
            TransformButtons(c.transform);
            if (GUILayout.Button("Löschen (Entf)", Theme.Danger)) _app.Tools.RequestDelete();
        }

        static string ActorName(string id)
        {
            var a = ActorRegistry.Get(id);
            return a != null ? a.Label : "–";
        }

        void InspectProp(PlacedProp p)
        {
            if (p == null) return;
            GUILayout.Label(p.name, Theme.Header);
            TransformButtons(p.transform);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Kleiner")) p.transform.localScale *= 0.9f;
            if (GUILayout.Button("Größer")) p.transform.localScale *= 1.1f;
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Duplizieren"))
            {
                var def = _app.Props.Catalog != null ? _app.Props.Catalog.Find(p.DefinitionId) : null;
                var copy = _app.Props.Spawn(def, p.transform.position + p.transform.right * 1.5f, p.transform.rotation, p.transform.localScale);
                if (copy != null) _app.Tools.Select(copy);
            }
            if (GUILayout.Button("Löschen (Entf)", Theme.Danger)) _app.Tools.RequestDelete();
        }
    }
}
