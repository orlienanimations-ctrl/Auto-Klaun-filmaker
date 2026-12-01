using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PMW.Actors;
using PMW.App;
using PMW.Life;
using PMW.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Kind = PMW.EditorTools.ContentImporter.ContentKind;

namespace PMW.EditorTools
{
    /// <summary>
    /// PMW Control Center: the central place to set up and configure the whole project without code.
    /// Each tab covers one area; the Content Manager accepts drag & drop from the Project window and the Hierarchy.
    /// </summary>
    public sealed class ControlCenterWindow : EditorWindow
    {
        static readonly string[] Tabs =
        {
            "Übersicht", "Content Manager", "Charaktere & Animationen", "Kleidung & Zubehör", "NPC & Leben",
            "GTA-Map & Navigation", "Gebäude & Innenräume", "Fahrzeuge", "Tiere", "Interaktionen",
            "Filmstudio & Kamera", "Prüfung & Konfiguration",
        };

        int _tab;
        Vector2 _scroll, _tabScroll;
        readonly Dictionary<Object, Editor> _editors = new Dictionary<Object, Editor>();

        [MenuItem("PMW/Control Center", priority = -101)]
        public static void Open() => GetWindow<ControlCenterWindow>("PMW Control Center").minSize = new Vector2(860, 560);

        void OnDisable()
        {
            foreach (var e in _editors.Values) if (e != null) DestroyImmediate(e);
            _editors.Clear();
        }

        void OnSelectionChange() => Repaint();
        void OnHierarchyChange() => Repaint();
        void OnProjectChange() => Repaint();

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(200)))
                {
                    EditorGUILayout.LabelField("POLYGON MOVIE WORLD", EditorStyles.boldLabel);
                    _tabScroll = EditorGUILayout.BeginScrollView(_tabScroll);
                    for (int i = 0; i < Tabs.Length; i++)
                        if (GUILayout.Toggle(_tab == i, Tabs[i], EditorStyles.toolbarButton, GUILayout.Height(24)) && _tab != i) { _tab = i; _scroll = Vector2.zero; GUI.FocusControl(null); }
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(Tabs[_tab], EditorStyles.largeLabel);
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    var settings = PMWEditorUtil.Settings(false);
                    if (settings == null && _tab != 0 && _tab != 11)
                    {
                        EditorGUILayout.HelpBox("Noch nicht eingerichtet: PMWSettings fehlt.", MessageType.Warning);
                        if (GUILayout.Button("Automatische Einrichtung starten", GUILayout.Height(30))) QuickSetup.Run();
                    }
                    else
                    {
                        switch (_tab)
                        {
                            case 0: DrawOverview(settings); break;
                            case 1: DrawContentManager(); break;
                            case 2: DrawCharacters(settings); break;
                            case 3: DrawAttachments(settings); break;
                            case 4: DrawLife(settings); break;
                            case 5: DrawMap(); break;
                            case 6: DrawInteriors(settings); break;
                            case 7: DrawVehicles(settings); break;
                            case 8: DrawAnimals(settings); break;
                            case 9: DrawInteractions(settings); break;
                            case 10: DrawFilm(settings); break;
                            case 11: DrawCheck(settings); break;
                        }
                    }
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        // ---- helpers ---------------------------------------------------------------------------

        void Inline(Object o)
        {
            if (o == null) return;
            if (!_editors.TryGetValue(o, out var ed) || ed == null) { ed = Editor.CreateEditor(o); _editors[o] = ed; }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) ed.OnInspectorGUI();
        }

        static void Prop(SerializedObject so, string name, string label = null)
        {
            var p = so.FindProperty(name);
            if (p != null) EditorGUILayout.PropertyField(p, label != null ? new GUIContent(label) : null, true);
        }

        static void Section(string title)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        /// <summary>Draws a drop area and returns the dropped objects (folders expanded) once a drop happens.</summary>
        static List<Object> DropArea(string text, float height = 60f)
        {
            var rect = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
            GUI.Box(rect, text, EditorStyles.helpBox);
            var e = Event.current;
            if (!rect.Contains(e.mousePosition) || DragAndDrop.objectReferences.Length == 0) return null;
            if (e.type == EventType.DragUpdated) { DragAndDrop.visualMode = DragAndDropVisualMode.Copy; e.Use(); return null; }
            if (e.type != EventType.DragPerform) return null;
            DragAndDrop.AcceptDrag();
            e.Use();
            var result = new List<Object>();
            foreach (var o in DragAndDrop.objectReferences)
            {
                string path = AssetDatabase.GetAssetPath(o);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    foreach (var g in AssetDatabase.FindAssets("t:Prefab t:AudioClip t:AnimationClip", new[] { path }))
                    {
                        string p = AssetDatabase.GUIDToAssetPath(g);
                        foreach (var a in LoadRelevant(p)) if (!result.Contains(a)) result.Add(a);
                    }
                }
                else if (!result.Contains(o)) result.Add(o);
            }
            return result;
        }

        static IEnumerable<Object> LoadRelevant(string path)
        {
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            if (main is GameObject || main is AudioClip || main is AnimationClip) { yield return main; yield break; }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) yield return c;
        }

        static void ListAssets<T>(IList<T> list, ref T selected) where T : Object
        {
            if (list == null) return;
            foreach (var item in list.ToList())
            {
                if (item == null) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Toggle(item == selected, item.name, EditorStyles.miniButtonLeft) && item != selected) selected = item;
                    if (GUILayout.Button("Zeigen", EditorStyles.miniButtonRight, GUILayout.Width(60))) EditorGUIUtility.PingObject(item);
                }
            }
        }

        // ---- 0 Übersicht -----------------------------------------------------------------------

        void DrawOverview(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Hier wird das ganze Projekt eingerichtet und konfiguriert. Links die Bereiche, rechts die Einstellungen. Alles Gesetzte wird in Assets/_Project gespeichert; deine Map-Szene wird nur verändert, wenn du dort ausdrücklich etwas anwendest.", MessageType.Info);
            if (GUILayout.Button("Automatische Einrichtung (findet Synty-Inhalte, legt Assets, Animator, Leben und Interaktionen an)", GUILayout.Height(34))) QuickSetup.Run();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Setup Wizard (Schritt für Schritt)")) SetupWizard.Open();
                if (GUILayout.Button("Interaktions-Editor")) InteractionEditorWindow.Open();
                if (GUILayout.Button("Testszene erstellen")) LifeTools.CreateTestScene();
            }
            if (s == null) return;
            Section("Stand");
            var a = s.Actors;
            EditorGUILayout.LabelField("Charaktere", a != null ? a.Characters.Count.ToString() : "–");
            EditorGUILayout.LabelField("Fahrzeuge", a != null ? a.Vehicles.Count.ToString() : "–");
            EditorGUILayout.LabelField("Tiere", a != null ? a.Animals.Count.ToString() : "–");
            EditorGUILayout.LabelField("Requisiten", s.Props != null ? s.Props.Props.Count.ToString() : "–");
            EditorGUILayout.LabelField("Interaktionen", s.Interactions.Count.ToString());
            EditorGUILayout.LabelField("Innenräume", s.Interiors.Count.ToString());
            EditorGUILayout.LabelField("Leben eingerichtet", s.Life != null ? "ja" : "nein");
            EditorGUILayout.LabelField("Szene vorbereitet (WorldRoot)", Object.FindAnyObjectByType<WorldRoot>() != null ? "ja" : "nein");
            var findings = PMWValidator.Run();
            int err = findings.Count(f => f.Severity == Severity.Error), warn = findings.Count(f => f.Severity == Severity.Warning);
            EditorGUILayout.LabelField("Prüfung", $"{err} Fehler, {warn} Warnungen");
            if ((err > 0 || warn > 0) && GUILayout.Button("Zur Prüfung")) _tab = 11;
        }

        // ---- 1 Content Manager -----------------------------------------------------------------

        sealed class Item { public Object Obj; public Kind Kind; public string ClipSlot; }
        readonly List<Item> _items = new List<Item>();
        InteractionDefinition _hierarchyInteraction;
        InteriorDefinition _entranceInterior;
        static string[] s_ClipSlots;

        static string[] ClipSlots()
        {
            if (s_ClipSlots == null)
                s_ClipSlots = typeof(LocomotionClipSet).GetFields(BindingFlags.Public | BindingFlags.Instance)
                    .Where(f => f.FieldType == typeof(AnimationClip)).Select(f => f.Name).ToArray();
            return s_ClipSlots;
        }

        static readonly (string slot, string[] words)[] SlotWords =
        {
            ("Idle", new[] { "idle" }), ("Walk", new[] { "walk" }), ("Run", new[] { "run", "sprint", "jog" }),
            ("Jump", new[] { "jump" }), ("Fall", new[] { "fall" }), ("Sit", new[] { "sit" }), ("Lie", new[] { "lie", "sleep", "lay" }),
            ("Eat", new[] { "eat" }), ("Drink", new[] { "drink" }), ("Talk", new[] { "talk", "convers" }), ("Use", new[] { "use", "interact", "pickup" }),
            ("Relax", new[] { "relax", "lean" }), ("Wash", new[] { "wash", "shower" }),
        };

        static string GuessSlot(string name)
        {
            name = name.ToLowerInvariant();
            foreach (var (slot, words) in SlotWords) if (words.Any(name.Contains)) return slot;
            return "Emote1";
        }

        void DrawContentManager()
        {
            EditorGUILayout.HelpBox("Prefabs, Ordner, Animationen und Sounds aus dem Project-Fenster hierher ziehen – oder Objekte aus der Hierarchy (z. B. Türen, Kühlschränke, Hauseingänge deiner Map). PMW schlägt die Art vor; du kannst sie pro Eintrag ändern und dann übernehmen.", MessageType.Info);
            var dropped = DropArea("Hierher ziehen (Project-Fenster oder Hierarchy)", 70);
            if (dropped != null)
                foreach (var o in dropped)
                    if (o != null && !_items.Exists(i => i.Obj == o))
                        _items.Add(new Item { Obj = o, Kind = ContentImporter.Classify(o), ClipSlot = o is AnimationClip ? GuessSlot(o.name) : null });
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Aktuelle Auswahl hinzufügen"))
                    foreach (var o in Selection.objects)
                        if (!_items.Exists(i => i.Obj == o)) _items.Add(new Item { Obj = o, Kind = ContentImporter.Classify(o), ClipSlot = o is AnimationClip ? GuessSlot(o.name) : null });
                GUI.enabled = _items.Count > 0;
                if (GUILayout.Button("Liste leeren")) _items.Clear();
                GUI.enabled = true;
            }
            if (_items.Count == 0) return;

            Section($"{_items.Count} Einträge");
            var slots = ClipSlots();
            foreach (var it in _items.ToList())
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(it.Obj, typeof(Object), true, GUILayout.MinWidth(180));
                    it.Kind = (Kind)EditorGUILayout.EnumPopup(it.Kind, GUILayout.Width(150));
                    if (it.Kind == Kind.Animation)
                    {
                        int idx = Mathf.Max(0, Array.IndexOf(slots, it.ClipSlot));
                        it.ClipSlot = slots[EditorGUILayout.Popup(idx, slots, GUILayout.Width(90))];
                    }
                    if (GUILayout.Button("x", GUILayout.Width(22))) _items.Remove(it);
                }
                string problem = Problem(it);
                if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            }

            if (_items.Any(i => i.Kind == Kind.Interaktionsobjekt))
                _hierarchyInteraction = (InteractionDefinition)EditorGUILayout.ObjectField("Interaktion für Interaktionsobjekte", _hierarchyInteraction, typeof(InteractionDefinition), false);
            if (_items.Any(i => i.Kind == Kind.Gebaeudeeingang))
                _entranceInterior = (InteriorDefinition)EditorGUILayout.ObjectField("Innenraum für Eingänge", _entranceInterior, typeof(InteriorDefinition), false);
            if (_items.Any(i => i.Kind == Kind.Interaktionsobjekt) && _hierarchyInteraction == null)
                EditorGUILayout.HelpBox("Ohne gewählte Interaktion werden Interaktionsobjekte über die Leben-Regeln (Name → Aktivität) eingerichtet.", MessageType.None);

            EditorGUILayout.Space(6);
            if (GUILayout.Button("Alles übernehmen", GUILayout.Height(30))) ApplyItems();
        }

        static string Problem(Item it)
        {
            bool persistent = EditorUtility.IsPersistent(it.Obj);
            switch (it.Kind)
            {
                case Kind.Charakter:
                case Kind.Fahrzeug:
                case Kind.Tier:
                case Kind.Requisite:
                case Kind.Innenraum:
                    return persistent && it.Obj is GameObject ? null : "Diese Art braucht ein Prefab aus dem Project-Fenster.";
                case Kind.Audio: return it.Obj is AudioClip ? null : "Kein AudioClip.";
                case Kind.Animation: return it.Obj is AnimationClip ? null : "Kein AnimationClip.";
                case Kind.Interaktionsobjekt:
                case Kind.Gebaeudeeingang:
                case Kind.Spawnpunkt:
                    return !persistent && it.Obj is GameObject ? null : "Diese Art braucht ein Objekt aus der Hierarchy (Szene).";
            }
            return null;
        }

        void ApplyItems()
        {
            var ok = _items.Where(i => Problem(i) == null && i.Kind != Kind.Ignorieren).ToList();
            IEnumerable<string> Paths(Kind k) => ok.Where(i => i.Kind == k).Select(i => AssetDatabase.GetAssetPath(i.Obj));
            var log = new List<string>();
            PMWEditorUtil.CreateBaseAssets();

            int n = ContentImporter.ImportCharacters(Paths(Kind.Charakter).ToList(), true); if (n > 0) log.Add($"{n} Charaktere");
            n = ContentImporter.ImportVehicles(Paths(Kind.Fahrzeug).ToList()); if (n > 0) log.Add($"{n} Fahrzeuge");
            n = ContentImporter.ImportAnimals(Paths(Kind.Tier).ToList()); if (n > 0) log.Add($"{n} Tiere");
            n = ContentImporter.ImportProps(Paths(Kind.Requisite).ToList()); if (n > 0) log.Add($"{n} Requisiten");
            n = ContentImporter.ImportAudio(ok.Where(i => i.Kind == Kind.Audio).Select(i => (AudioClip)i.Obj).ToList()); if (n > 0) log.Add($"{n} Sounds");

            n = 0;
            foreach (var it in ok.Where(i => i.Kind == Kind.Innenraum)) { CreateInterior((GameObject)it.Obj); n++; }
            if (n > 0) log.Add($"{n} Innenräume");

            var clips = ok.Where(i => i.Kind == Kind.Animation).ToList();
            if (clips.Count > 0)
            {
                var set = PMWEditorUtil.LoadOrCreate<LocomotionClipSet>(PMWPaths.ClipSet);
                var so = new SerializedObject(set);
                foreach (var it in clips) { var p = so.FindProperty(it.ClipSlot); if (p != null) p.objectReferenceValue = it.Obj; }
                so.ApplyModifiedPropertiesWithoutUndo();
                AnimatorBuilder.Build(set);
                log.Add($"{clips.Count} Animationen (Animator neu gebaut)");
            }

            n = 0;
            foreach (var it in ok.Where(i => i.Kind == Kind.Interaktionsobjekt))
            {
                var go = (GameObject)it.Obj;
                if (_hierarchyInteraction != null) ApplyInteraction(go, _hierarchyInteraction);
                else
                {
                    var match = LifeTools.FindCandidates(new[] { go });
                    var rule = match.Count > 0 ? match[0].rule : null;
                    if (rule != null) LifeTools.ApplyUndoable(match[0].go, rule);
                    else InteractionTemplates.EnsureSmartObject(go, SlotLayout.Front, 0.5f, go.name);
                }
                n++;
            }
            if (n > 0) log.Add($"{n} Interaktionsobjekte");

            n = 0;
            foreach (var it in ok.Where(i => i.Kind == Kind.Gebaeudeeingang)) { AddEntrance((GameObject)it.Obj, _entranceInterior); n++; }
            if (n > 0) log.Add($"{n} Gebäudeeingänge");

            n = 0;
            foreach (var it in ok.Where(i => i.Kind == Kind.Spawnpunkt))
            {
                var go = (GameObject)it.Obj;
                if (go.GetComponent<SpawnPoint>() == null) Undo.AddComponent<SpawnPoint>(go);
                n++;
            }
            if (n > 0) { log.Add($"{n} Spawnpunkte"); PMWEditorUtil.MarkSceneDirty(); }

            _items.RemoveAll(i => ok.Contains(i));
            AssetDatabase.SaveAssets();
            string msg = log.Count > 0 ? "Übernommen: " + string.Join(", ", log) + "." : "Nichts übernommen.";
            Debug.Log("[PMW] Content Manager – " + msg);
            ShowNotification(new GUIContent(msg));
        }

        static void ApplyInteraction(GameObject go, InteractionDefinition def)
        {
            InteractionAssets.ApplyToObject(go, def);
            var settings = PMWEditorUtil.Settings();
            if (!settings.Interactions.Contains(def)) { settings.Interactions.Add(def); EditorUtility.SetDirty(settings); }
        }

        static BuildingEntrance AddEntrance(GameObject go, InteriorDefinition interior)
        {
            var e = go.GetComponent<BuildingEntrance>();
            if (e == null) e = Undo.AddComponent<BuildingEntrance>(go);
            Undo.RecordObject(e, "PMW Eingang");
            if (interior != null) e.Interior = interior;
            if (go.GetComponentInChildren<Collider>() == null) PropService.EnsureCollider(go);
            EditorUtility.SetDirty(e);
            PMWEditorUtil.MarkSceneDirty();
            return e;
        }

        static InteriorDefinition CreateInterior(GameObject prefab)
        {
            var settings = PMWEditorUtil.Settings();
            PMWEditorUtil.EnsureFolder(PMWPaths.Interiors);
            string id = PMWEditorUtil.MakeId(prefab.name);
            var def = PMWEditorUtil.LoadOrCreate<InteriorDefinition>($"{PMWPaths.Interiors}/Interior_{id}.asset");
            def.Id = id;
            if (string.IsNullOrEmpty(def.DisplayName) || def.DisplayName == "Innenraum") def.DisplayName = PMWEditorUtil.NiceName(prefab.name);
            def.Prefab = prefab;
            EditorUtility.SetDirty(def);
            if (!settings.Interiors.Contains(def)) { settings.Interiors.Add(def); EditorUtility.SetDirty(settings); }
            AssetDatabase.SaveAssets();
            return def;
        }

        // ---- 2 Charaktere & Animationen ------------------------------------------------------

        CharacterDefinition _character;

        void DrawCharacters(PMWSettings s)
        {
            var so = new SerializedObject(s);
            Prop(so, "DefaultPlayer", "Spielfigur zum Start");
            Prop(so, "CharacterController", "Animator Controller (alle Figuren)");
            so.ApplyModifiedProperties();

            var dropped = DropArea("Charakter-Prefabs (oder Ordner) hierher ziehen = importieren", 44);
            if (dropped != null)
                ShowNotification(new GUIContent(ContentImporter.ImportCharacters(dropped.OfType<GameObject>().Where(EditorUtility.IsPersistent).Select(AssetDatabase.GetAssetPath).ToList(), true) + " Charaktere importiert"));

            Section($"Charaktere ({s.Actors.Characters.Count})");
            ListAssets(s.Actors.Characters, ref _character);
            if (_character != null) Inline(_character);

            Section("Animationen");
            var set = AssetDatabase.LoadAssetAtPath<LocomotionClipSet>(PMWPaths.ClipSet);
            if (set == null)
            {
                if (GUILayout.Button("Animations-Set anlegen")) PMWEditorUtil.LoadOrCreate<LocomotionClipSet>(PMWPaths.ClipSet);
                return;
            }
            EditorGUILayout.HelpBox("Clips einfach in die Felder ziehen, oder im Content Manager mehrere Clips auf einmal zuordnen. Danach „Animator neu bauen“.", MessageType.None);
            Inline(set);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Leere Felder automatisch suchen")) ShowNotification(new GUIContent(AnimatorBuilder.AutoAssign(set) + " Clips gefunden"));
                if (GUILayout.Button("Animator neu bauen")) { var c = AnimatorBuilder.Build(set); if (c != null) { s.CharacterController = c; EditorUtility.SetDirty(s); } }
            }
        }

        // ---- 3 Kleidung & Zubehör ------------------------------------------------------------

        CharacterDefinition _dressChar;
        HumanBodyBones _dropBone = HumanBodyBones.Head;

        void DrawAttachments(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Zubehör (Hüte, Brillen, Taschen, Kleidungsteile als Prefab) wird an Knochen der Figur gehängt. Im Spiel per Admin-Konsole (F2 → Charakter) an-/ausschaltbar; der Zustand wird mitgespeichert und im Film abgespielt. Synty-Modelle mit verschiedenen Outfits als eigene Charaktere importieren und im Charakter-Editor wechseln.", MessageType.Info);
            var names = s.Actors.Characters.Where(c => c != null).Select(c => c.Label).ToArray();
            if (names.Length == 0) { EditorGUILayout.HelpBox("Noch keine Charaktere importiert.", MessageType.Warning); return; }
            int idx = Mathf.Max(0, s.Actors.Characters.IndexOf(_dressChar));
            idx = EditorGUILayout.Popup("Charakter", Mathf.Min(idx, names.Length - 1), names);
            _dressChar = s.Actors.Characters.Where(c => c != null).ElementAt(idx);

            _dropBone = (HumanBodyBones)EditorGUILayout.EnumPopup("Knochen für neue Teile", _dropBone);
            var dropped = DropArea("Zubehör-Prefabs hierher ziehen = als Teil hinzufügen", 44);
            if (dropped != null)
            {
                Undo.RecordObject(_dressChar, "PMW Zubehör");
                foreach (var go in dropped.OfType<GameObject>().Where(EditorUtility.IsPersistent))
                    _dressChar.Attachments.Add(new AttachmentSlot { Name = PMWEditorUtil.NiceName(go.name), Prefab = go, Bone = _dropBone });
                EditorUtility.SetDirty(_dressChar);
            }
            var so = new SerializedObject(_dressChar);
            Prop(so, "Attachments", "Zubehör-Teile");
            so.ApplyModifiedProperties();
        }

        // ---- 4 NPC & Leben ---------------------------------------------------------------------

        void DrawLife(PMWSettings s)
        {
            var so = new SerializedObject(s);
            Prop(so, "ExtrasCount", "Anzahl Statisten");
            Prop(so, "ExtrasRadius", "Radius um Spieler (m)");
            Prop(so, "ExtrasPool", "Statisten-Figuren (leer = alle)");
            Prop(so, "SwitchIncludesExtras", "Figurwechsel auch auf Statisten");
            Prop(so, "Life", "Leben-Einstellungen");
            so.ApplyModifiedProperties();
            if (s.Life == null)
            {
                if (GUILayout.Button("Leben-Assets anlegen (Bedürfnisse, Aktivitäten, Tagesablauf, Regeln)", GUILayout.Height(28))) LifeTools.CreateLifeAssets();
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Interaktionsobjekte finden (Vorschau)")) Debug.Log(LifeTools.PreviewScene());
                if (GUILayout.Button("Interaktionsobjekte in Szene anlegen …")) LifeTools.ApplyToScene();
                if (GUILayout.Button("Aus Auswahl …")) SmartObjectWindow.Open();
            }
            Section("Grundeinstellungen");
            Inline(s.Life);
            if (s.Life.DefaultRoutine != null) { Section("Tagesablauf"); Inline(s.Life.DefaultRoutine); }
            if (s.Life.Rules != null) { Section("Regeln: Objektname → Aktivität"); Inline(s.Life.Rules); }
        }

        // ---- 5 GTA-Map & Navigation ------------------------------------------------------------

        void DrawMap()
        {
            var root = Object.FindAnyObjectByType<WorldRoot>();
            EditorGUILayout.HelpBox(root != null ? "Szene ist vorbereitet (WorldRoot vorhanden)." : "Öffne deine Map-Szene und klicke „Szene vorbereiten“. Es wird nur ein PMW-Objekt hinzugefügt, die Map selbst bleibt unverändert.", root != null ? MessageType.Info : MessageType.Warning);
            if (GUILayout.Button("1. Aktuelle Szene vorbereiten")) WorldTools.PrepareScene();
            Section("Orte (an der Scene-View-Mitte)");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Spawnpunkt")) WorldTools.AddSpawnPoint();
                if (GUILayout.Button("Missions-Marker")) WorldTools.AddMissionMarker();
                if (GUILayout.Button("Nav-Bereich")) WorldTools.AddNavArea();
            }
            Section("Navigation & Kollision");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Alle Nav-Bereiche backen")) WorldTools.BakeAllNavAreas();
                if (GUILayout.Button("Fehlende Collider ergänzen")) WorldTools.AddMissingColliders();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Szene zu Build Settings")) WorldTools.AddSceneToBuild();
                if (GUILayout.Button("Look-Volume (Filmlooks)")) WorldTools.AddLookSlot();
            }
            Section("Objekte der Szene");
            EditorGUILayout.LabelField("Spawnpunkte", WorldRoot.FindAll<SpawnPoint>().Count.ToString());
            EditorGUILayout.LabelField("Nav-Bereiche", WorldRoot.FindAll<NavArea>().Count.ToString());
            EditorGUILayout.LabelField("Gebäudeeingänge", WorldRoot.FindAll<BuildingEntrance>().Count.ToString());
            EditorGUILayout.LabelField("Interaktionsobjekte", WorldRoot.FindAll<SmartObject>().Count.ToString());
            var dropped = DropArea("Hierarchy-Objekte hierher ziehen = als Spawnpunkt markieren", 40);
            if (dropped != null)
                foreach (var go in dropped.OfType<GameObject>().Where(g => !EditorUtility.IsPersistent(g)))
                    if (go.GetComponent<SpawnPoint>() == null) { Undo.AddComponent<SpawnPoint>(go); PMWEditorUtil.MarkSceneDirty(); }
        }

        // ---- 6 Gebäude & Innenräume ------------------------------------------------------------

        InteriorDefinition _interior;
        ModularKit _kit;
        string _roomName = "Wohnung";
        int _roomW = 4, _roomD = 3;
        string _north = "WWFW", _south = "WDWW", _east = "WFW", _west = "WWW";
        bool _ceiling = true;
        GameObject _lastRoom;

        void DrawInteriors(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Innenräume werden beim Betreten weit abseits der Map geladen (eigene Navigation) – die Map bleibt unverändert. Ablauf: Innenraum-Prefab anlegen (fertig oder mit dem Raumbaukasten), dann an der Haustür der Map einen Gebäudeeingang setzen.", MessageType.Info);
            var dropped = DropArea("Innenraum-Prefabs hierher ziehen = Innenraum anlegen", 40);
            if (dropped != null) foreach (var go in dropped.OfType<GameObject>().Where(EditorUtility.IsPersistent)) _interior = CreateInterior(go);

            Section($"Innenräume ({s.Interiors.Count})");
            ListAssets(s.Interiors, ref _interior);
            if (_interior != null)
            {
                Inline(_interior);
                if (_interior.Prefab != null && _interior.Prefab.transform.Find(_interior.EntryPointName) == null)
                    EditorGUILayout.HelpBox($"Im Prefab fehlt ein Kindobjekt „{_interior.EntryPointName}“ – dort erscheint die Figur. Ohne wird die Prefab-Mitte benutzt.", MessageType.Warning);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUI.enabled = Selection.activeGameObject != null && !EditorUtility.IsPersistent(Selection.activeGameObject);
                    if (GUILayout.Button("Ausgewähltes Map-Objekt wird Eingang zu diesem Innenraum")) { AddEntrance(Selection.activeGameObject, _interior); ShowNotification(new GUIContent("Eingang gesetzt")); }
                    GUI.enabled = true;
                }
            }

            Section("Raumbaukasten (modulare Synty-Teile)");
            _kit = (ModularKit)EditorGUILayout.ObjectField("Bausatz", _kit, typeof(ModularKit), false);
            if (_kit == null)
            {
                if (GUILayout.Button("Neuen Bausatz anlegen"))
                {
                    PMWEditorUtil.EnsureFolder(PMWPaths.Interiors);
                    _kit = PMWEditorUtil.LoadOrCreate<ModularKit>(AssetDatabase.GenerateUniqueAssetPath(PMWPaths.Interiors + "/ModularKit.asset"));
                }
                return;
            }
            Inline(_kit);
            _roomName = EditorGUILayout.TextField("Name", _roomName);
            _roomW = EditorGUILayout.IntSlider("Breite (Kacheln)", _roomW, 1, 12);
            _roomD = EditorGUILayout.IntSlider("Tiefe (Kacheln)", _roomD, 1, 12);
            EditorGUILayout.LabelField("Wände: je Kachel ein Buchstabe – W Wand, D Tür, F Fenster, - offen", EditorStyles.miniLabel);
            _north = EditorGUILayout.TextField("Nord", _north);
            _south = EditorGUILayout.TextField("Süd (Eingang)", _south);
            _east = EditorGUILayout.TextField("Ost", _east);
            _west = EditorGUILayout.TextField("West", _west);
            _ceiling = EditorGUILayout.Toggle("Decke", _ceiling);
            GUI.enabled = _kit.Floor != null && _kit.Wall != null;
            if (GUILayout.Button("Raum in der Szene bauen", GUILayout.Height(26)))
            {
                var prev = RoomBuilder.Instantiate;
                RoomBuilder.Instantiate = (p, parent) => (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
                try { _lastRoom = RoomBuilder.Build(_kit, _roomName, _roomW, _roomD, _north, _south, _east, _west, _ceiling, true); }
                finally { RoomBuilder.Instantiate = prev; }
                _lastRoom.transform.position = WorldTools.SceneViewGroundPoint();
                Undo.RegisterCreatedObjectUndo(_lastRoom, "PMW Raum bauen");
                Selection.activeGameObject = _lastRoom;
            }
            GUI.enabled = true;
            if (_kit.Floor == null || _kit.Wall == null) EditorGUILayout.HelpBox("Im Bausatz mindestens Boden und Wand setzen.", MessageType.Warning);
            if (_lastRoom != null)
            {
                EditorGUILayout.HelpBox("Raum gebaut. Jetzt Möbel hineinstellen (Interaktionsobjekte zuweisen) und dann als Innenraum speichern.", MessageType.None);
                if (GUILayout.Button("Als Innenraum speichern (Prefab + Definition)"))
                {
                    PMWEditorUtil.EnsureFolder(PMWPaths.Interiors);
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{PMWPaths.Interiors}/{PMWEditorUtil.MakeId(_lastRoom.name)}.prefab");
                    var saved = _lastRoom.transform.position;
                    _lastRoom.transform.position = Vector3.zero;
                    var prefab = PrefabUtility.SaveAsPrefabAsset(_lastRoom, path);
                    _lastRoom.transform.position = saved;
                    if (prefab != null) { _interior = CreateInterior(prefab); ShowNotification(new GUIContent("Innenraum gespeichert")); }
                }
            }
        }

        // ---- 7 Fahrzeuge / 8 Tiere ------------------------------------------------------------

        VehicleDefinition _vehicle;
        AnimalDefinition _animal;

        void DrawVehicles(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Fahrzeuge können ab-/aufgeschlossen werden (Zustand „verriegelt“, wird mit aufgenommen). Fahrersitz und Ausstiegspunkt sind lokale Positionen relativ zum Fahrzeug.", MessageType.None);
            var dropped = DropArea("Fahrzeug-Prefabs hierher ziehen = importieren", 40);
            if (dropped != null) ShowNotification(new GUIContent(ContentImporter.ImportVehicles(dropped.OfType<GameObject>().Where(EditorUtility.IsPersistent).Select(AssetDatabase.GetAssetPath).ToList()) + " Fahrzeuge importiert"));
            Section($"Fahrzeuge ({s.Actors.Vehicles.Count})");
            ListAssets(s.Actors.Vehicles, ref _vehicle);
            if (_vehicle != null) Inline(_vehicle);
        }

        void DrawAnimals(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Tiere sind eine eigene Darsteller-Art: sie haben Bedürfnisse (Hunger, Durst, Energie), laufen über die Navigation, fressen an Futternäpfen (Objektname „Futternapf“/„bowl“), können gestreichelt, gesteuert, aufgenommen und im Film abgespielt werden. Der Animator braucht einen Float-Parameter „Speed“.", MessageType.Info);
            var dropped = DropArea("Tier-Prefabs hierher ziehen = importieren", 40);
            if (dropped != null) ShowNotification(new GUIContent(ContentImporter.ImportAnimals(dropped.OfType<GameObject>().Where(EditorUtility.IsPersistent).Select(AssetDatabase.GetAssetPath).ToList()) + " Tiere importiert"));
            Section($"Tiere ({s.Actors.Animals.Count})");
            ListAssets(s.Actors.Animals, ref _animal);
            if (_animal == null) return;
            Inline(_animal);
            if (_animal.Controller == null) EditorGUILayout.HelpBox("Kein Animator Controller – das Tier bewegt sich, spielt aber keine Animation.", MessageType.Warning);
            else if (!HasSpeedParam(_animal.Controller)) EditorGUILayout.HelpBox("Der Controller hat keinen Float-Parameter „Speed“ – Laufanimationen werden nicht gesteuert.", MessageType.Warning);
        }

        internal static bool HasSpeedParam(RuntimeAnimatorController rc)
        {
            var ac = rc as UnityEditor.Animations.AnimatorController;
            if (ac == null && rc is AnimatorOverrideController oc) ac = oc.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            return ac == null || ac.parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float);
        }

        // ---- 9 Interaktionen -------------------------------------------------------------------

        InteractionDefinition _applyDef;

        void DrawInteractions(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Interaktionen bestehen aus Bausteinen (Voraussetzung, Bewegung, Animation, Objektaktion, Eingabe, Zustand, Ergebnis, Abschluss). Sie sind Vorlagen und können beliebig vielen Objekten zugewiesen werden.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Interaktions-Editor öffnen", GUILayout.Height(28))) InteractionEditorWindow.Open();
                if (GUILayout.Button("Mitgelieferte Vorlagen anlegen", GUILayout.Height(28))) InteractionAssets.CreateTemplateAssets();
            }
            var all = InteractionAssets.AllDefinitions();
            Section($"Vorlagen ({all.Count})");
            foreach (var d in all)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Toggle(_applyDef == d, $"{d.Category} / {d.Label}", EditorStyles.miniButtonLeft)) _applyDef = d;
                    EditorGUILayout.LabelField($"{d.Steps.Count} Bausteine", EditorStyles.miniLabel, GUILayout.Width(80));
                    if (GUILayout.Button("Bearbeiten", EditorStyles.miniButtonRight, GUILayout.Width(80))) InteractionEditorWindow.Open(d);
                }
            Section("Zuweisen");
            EditorGUILayout.LabelField("Gewählt", _applyDef != null ? _applyDef.Label : "–");
            var dropped = DropArea("Objekte aus der Hierarchy hierher ziehen = gewählte Interaktion zuweisen", 50);
            if (dropped != null && _applyDef != null)
            {
                int n = 0;
                foreach (var go in dropped.OfType<GameObject>().Where(g => !EditorUtility.IsPersistent(g))) { ApplyInteraction(go, _applyDef); n++; }
                ShowNotification(new GUIContent($"{_applyDef.Label} → {n} Objekte"));
            }
            GUI.enabled = _applyDef != null && Selection.gameObjects.Length > 0;
            if (GUILayout.Button($"Auf Auswahl anwenden ({Selection.gameObjects.Length})"))
                foreach (var go in Selection.gameObjects.Where(g => !EditorUtility.IsPersistent(g))) ApplyInteraction(go, _applyDef);
            GUI.enabled = true;
            var so = new SerializedObject(s);
            Section("Im Spiel verfügbar (Admin-Konsole → Welt)");
            Prop(so, "Interactions", "Interaktionen");
            so.ApplyModifiedProperties();
        }

        // ---- 10 Filmstudio & Kamera ------------------------------------------------------------

        void DrawFilm(PMWSettings s)
        {
            EditorGUILayout.HelpBox("Aufnahmen (Takes) speichern Bewegungen aller Darsteller und alle Objektzustände (Türen, Kühlschrankinhalt, Zettel, Fahrzeug-Schlösser, besetzte Stühle). Im Filmeditor werden sie zu Sequenzen geschnitten und exportiert.", MessageType.Info);
            var so = new SerializedObject(s);
            Section("Aufnahme");
            Prop(so, "RecordingSampleRate", "Abtastrate (Hz)");
            Prop(so, "AutoDirectNewTakes", "Neue Takes automatisch inszenieren");
            Section("Export");
            Prop(so, "ExportWidth", "Breite");
            Prop(so, "ExportHeight", "Höhe");
            Prop(so, "ExportFps", "Bilder/s");
            Prop(so, "FfmpegPath", "ffmpeg-Pfad (optional, für MP4)");
            Section("Welt & Ton");
            Prop(so, "Environment", "Umgebung/Wetter");
            Prop(so, "Audio", "Audio-Bibliothek");
            Prop(so, "MenuMusicId", "Menümusik");
            so.ApplyModifiedProperties();
            Section("Speicherorte");
            EditorGUILayout.LabelField("Produktionen & Takes", Application.persistentDataPath);
            if (GUILayout.Button("Ordner öffnen")) EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        // ---- 11 Prüfung & Konfiguration ----------------------------------------------------------

        List<Finding> _findings;

        void DrawCheck(PMWSettings s)
        {
            if (GUILayout.Button("Projekt jetzt prüfen", GUILayout.Height(28)) || _findings == null) _findings = PMWValidator.Run();
            foreach (var f in _findings)
            {
                var type = f.Severity == Severity.Error ? MessageType.Error : f.Severity == Severity.Warning ? MessageType.Warning : MessageType.Info;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox(f.Full, type);
                    if (f.Context != null && GUILayout.Button("Zeigen", GUILayout.Width(60), GUILayout.Height(38))) { EditorGUIUtility.PingObject(f.Context); Selection.activeObject = f.Context; }
                }
            }
            if (s == null) return;
            Section("Alle Einstellungen (PMWSettings)");
            Inline(s);
        }
    }
}
