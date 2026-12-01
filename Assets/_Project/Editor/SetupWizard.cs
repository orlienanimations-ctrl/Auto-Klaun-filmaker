using System.Collections.Generic;
using PMW.Gameplay;
using PMW.World;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>
    /// One window that sets up the whole project: base assets, animations, characters, vehicles, props,
    /// audio, the world scene and a final check. Menu: PMW > Setup Wizard.
    /// </summary>
    public sealed class SetupWizard : EditorWindow
    {
        const string PrefKey = "PMW.Setup.";
        string _charFolder, _vehicleFolder, _propFolder, _audioFolder;
        Vector2 _scroll;
        List<Finding> _findings;
        LocomotionClipSet _clips;
        string _scanSummary;
        string _lifePreview;

        [MenuItem("PMW/Setup Wizard", priority = -100)]
        public static void Open() => GetWindow<SetupWizard>("PMW Setup").minSize = new Vector2(520, 600);

        void OnEnable()
        {
            _charFolder = EditorPrefs.GetString(PrefKey + "chars", "");
            _vehicleFolder = EditorPrefs.GetString(PrefKey + "vehicles", "");
            _propFolder = EditorPrefs.GetString(PrefKey + "props", "");
            _audioFolder = EditorPrefs.GetString(PrefKey + "audio", "");
            _clips = AssetDatabase.LoadAssetAtPath<LocomotionClipSet>(PMWPaths.ClipSet);
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("POLYGON MOVIE WORLD – Einrichtung", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Schritte von oben nach unten ausführen. Jeder Schritt kann gefahrlos wiederholt werden.", MessageType.None);

            var settings = PMWEditorUtil.Settings(false);

            // 0 ------------------------------------------------------------------------------
            Step("Schnellstart", settings != null && settings.Actors != null && settings.Actors.Characters.Count > 0 && WorldRoot.FindFirst<WorldRoot>() != null);
            EditorGUILayout.HelpBox("Map-Szene öffnen, Scene View an die Startstelle bewegen, dann klicken. Erkennt alle Synty-POLYGON-Pakete " +
                                    "automatisch und führt die Schritte 1–7 + 9 aus. Danach unten die Ergebnisse prüfen.", MessageType.Info);
            if (GUILayout.Button("Komplett-Einrichtung (1 Klick)", GUILayout.Height(32))) QuickSetup.Run();
            if (GUILayout.Button("Nur Synty-Pakete erkennen (Vorschau)"))
                _scanSummary = SyntyScanner.Scan().Summary;
            if (!string.IsNullOrEmpty(_scanSummary)) EditorGUILayout.LabelField(_scanSummary, EditorStyles.wordWrappedLabel);

            // 1 ------------------------------------------------------------------------------
            Step("1. Grundeinrichtung", settings != null && PlayerSettings.colorSpace == ColorSpace.Linear);
            if (GUILayout.Button("Basis-Assets anlegen (PMWSettings, Kataloge) + Linear Color Space"))
            {
                settings = PMWEditorUtil.CreateBaseAssets();
                if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
                Selection.activeObject = settings;
            }
            if (settings != null && GUILayout.Button("PMWSettings anzeigen")) Selection.activeObject = settings;

            // 2 ------------------------------------------------------------------------------
            Step("2. Animationen", settings != null && settings.CharacterController != null);
            EditorGUILayout.HelpBox("Benötigt humanoide Animationen (z. B. Synty 'Animation Base Locomotion' oder Mixamo).", MessageType.None);
            _clips = (LocomotionClipSet)EditorGUILayout.ObjectField("Clip Set", _clips, typeof(LocomotionClipSet), false);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clip Set anlegen + Clips automatisch suchen"))
                {
                    _clips = PMWEditorUtil.LoadOrCreate<LocomotionClipSet>(PMWPaths.ClipSet);
                    int n = AnimatorBuilder.AutoAssign(_clips);
                    Debug.Log($"[PMW] {n} Clips zugeordnet. Bitte im Clip Set prüfen.");
                    Selection.activeObject = _clips;
                }
                GUI.enabled = _clips != null;
                if (GUILayout.Button("Animator Controller bauen")) { PMWEditorUtil.CreateBaseAssets(); AnimatorBuilder.Build(_clips); }
                GUI.enabled = true;
            }

            // 3-6 --------------------------------------------------------------------------
            Step("3. Charaktere", settings != null && settings.Actors != null && settings.Actors.Characters.Count > 0,
                settings != null && settings.Actors != null ? settings.Actors.Characters.Count + " importiert" : null);
            _charFolder = FolderField("Synty-Charakter-Ordner", _charFolder, "chars");
            if (GUILayout.Button("Charaktere importieren (Rigs → Humanoid)"))
                Report(ContentImporter.ImportCharacters(PMWEditorUtil.PrefabsIn(_charFolder), true), "Charaktere");
            if (settings != null)
            {
                var dp = (PMW.Actors.CharacterDefinition)EditorGUILayout.ObjectField("Standard-Spielfigur", settings.DefaultPlayer, typeof(PMW.Actors.CharacterDefinition), false);
                if (dp != settings.DefaultPlayer) { settings.DefaultPlayer = dp; EditorUtility.SetDirty(settings); }
            }

            Step("4. Fahrzeuge (optional)", settings != null && settings.Actors != null && settings.Actors.Vehicles.Count > 0,
                settings != null && settings.Actors != null ? settings.Actors.Vehicles.Count + " importiert" : null);
            _vehicleFolder = FolderField("Fahrzeug-Prefab-Ordner", _vehicleFolder, "vehicles");
            if (GUILayout.Button("Fahrzeuge importieren")) Report(ContentImporter.ImportVehicles(PMWEditorUtil.PrefabsIn(_vehicleFolder)), "Fahrzeuge");

            Step("5. Requisiten (optional)", settings != null && settings.Props != null && settings.Props.Props.Count > 0,
                settings != null && settings.Props != null ? settings.Props.Props.Count + " importiert" : null);
            _propFolder = FolderField("Requisiten-Prefab-Ordner", _propFolder, "props");
            if (GUILayout.Button("Requisiten importieren")) Report(ContentImporter.ImportProps(PMWEditorUtil.PrefabsIn(_propFolder)), "Requisiten");

            Step("6. Audio (optional)", settings != null && settings.Audio != null && settings.Audio.Entries.Count > 0,
                settings != null && settings.Audio != null ? settings.Audio.Entries.Count + " Einträge" : null);
            _audioFolder = FolderField("Audio-Ordner", _audioFolder, "audio");
            if (GUILayout.Button("Audio importieren (Ordnernamen: music / voice|dialog / amb / sonst SFX)"))
            {
                var clips = new List<AudioClip>();
                if (AssetDatabase.IsValidFolder(_audioFolder))
                    foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { _audioFolder }))
                        clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
                Report(ContentImporter.ImportAudio(clips), "Audio-Clips");
            }

            // 7 ------------------------------------------------------------------------------
            var root = WorldRoot.FindFirst<WorldRoot>();
            Step("7. Welt (aktuell geöffnete Szene = deine San-Andreas-Map)", root != null);
            EditorGUILayout.HelpBox("Map-Szene öffnen, Scene-View an die Startstelle bewegen, dann:", MessageType.None);
            if (GUILayout.Button("a) Szene vorbereiten (WorldRoot, Sonne, Spawn Point, Build Settings)")) WorldTools.PrepareScene();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("b) Collider ergänzen")) WorldTools.AddMissingColliders();
                if (GUILayout.Button("Spawn Point hier")) WorldTools.AddSpawnPoint();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("c) Nav Area hier anlegen")) WorldTools.AddNavArea();
                if (GUILayout.Button("d) Alle Nav Areas backen")) WorldTools.BakeAllNavAreas();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Missions-Marker hier")) WorldTools.AddMissionMarker();
                if (GUILayout.Button("Look-Volume anlegen")) WorldTools.AddLookSlot();
            }

            // Leben & Interaktion ---------------------------------------------------------------
            Step("Leben & Interaktion", settings != null && settings.Life != null);
            EditorGUILayout.HelpBox("Bedürfnisse, Aktivitäten, Tagesabläufe und Regeln, welche Objekte interaktiv werden " +
                                    "(Stuhl → Sitzen, Bett → Schlafen …). Alles danach im Inspector anpassbar.", MessageType.None);
            if (GUILayout.Button("Leben-Assets anlegen (vorhandene bleiben erhalten)")) Selection.activeObject = LifeTools.CreateLifeAssets();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Interaktionsobjekte finden (Vorschau)")) _lifePreview = LifeTools.PreviewScene();
                if (GUILayout.Button("Interaktionsobjekt aus Auswahl …")) LifeTools.OpenSmartObjectWindow();
            }
            if (!string.IsNullOrEmpty(_lifePreview)) EditorGUILayout.LabelField(_lifePreview + "\n(Zur Laufzeit automatisch – die Szene bleibt unverändert.)", EditorStyles.wordWrappedMiniLabel);
            if (settings != null && settings.Life != null && GUILayout.Button("LifeSettings anzeigen")) Selection.activeObject = settings.Life;

            // Testszene ---------------------------------------------------------------------------
            Step("Testszene (optional, eigene Szene)", AssetDatabase.LoadAssetAtPath<SceneAsset>(LifeTools.TestScenePath) != null);
            if (GUILayout.Button("Testszene erstellen – deine Map bleibt unberührt")) LifeTools.CreateTestScene();

            // 8 ------------------------------------------------------------------------------
            Step("8. Beispielmission (optional)", settings != null && settings.Missions.Count > 0);
            if (GUILayout.Button("Beispielmission 'Erster Dreh' anlegen (+ Marker an Scene-View)")) ExampleContent.CreateFirstShootMission();

            // 9 ------------------------------------------------------------------------------
            Step("9. Prüfen", _findings != null && !_findings.Exists(f => f.Severity == Severity.Error));
            if (GUILayout.Button("Projekt + Szene prüfen", GUILayout.Height(28))) _findings = PMWValidator.Run();
            if (_findings != null)
                foreach (var f in _findings)
                {
                    var type = f.Severity == Severity.Error ? MessageType.Error : f.Severity == Severity.Warning ? MessageType.Warning : MessageType.Info;
                    EditorGUILayout.HelpBox(f.Full, type);
                    if (f.Context != null && Event.current.type == EventType.MouseDown && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                        EditorGUIUtility.PingObject(f.Context);
                }

            EditorGUILayout.Space(10);
            EditorGUILayout.HelpBox("Danach: Play drücken. PMW startet automatisch in jeder Szene mit WorldRoot.", MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        static void Step(string title, bool done, string extra = null)
        {
            EditorGUILayout.Space(8);
            var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            EditorGUILayout.LabelField((done ? "✓ " : "○ ") + title + (extra != null ? "   (" + extra + ")" : ""), style);
        }

        string FolderField(string label, string value, string key)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var obj = string.IsNullOrEmpty(value) ? null : AssetDatabase.LoadAssetAtPath<DefaultAsset>(value);
                var picked = (DefaultAsset)EditorGUILayout.ObjectField(label, obj, typeof(DefaultAsset), false);
                string path = picked != null ? AssetDatabase.GetAssetPath(picked) : "";
                if (path != value && (path == "" || AssetDatabase.IsValidFolder(path)))
                {
                    EditorPrefs.SetString(PrefKey + key, path);
                    return path;
                }
                return value;
            }
        }

        static void Report(int n, string what) => Debug.Log($"[PMW] {n} {what} importiert.");
    }

    public static class ExampleContent
    {
        public static void CreateFirstShootMission()
        {
            var settings = PMWEditorUtil.CreateBaseAssets();
            PMWEditorUtil.EnsureFolder(PMWPaths.Missions);
            var m = PMWEditorUtil.LoadOrCreate<MissionDefinition>(PMWPaths.Missions + "/Mission_ErsterDreh.asset");
            m.Id = "first_shoot";
            m.Title = "Erster Dreh";
            m.Description = "Fahr zum Drehort, nimm eine Szene auf, schneide sie und exportiere deinen ersten Film.";
            m.Objectives = new List<Objective>
            {
                new Objective { Description = "Erreiche den Drehort (gelber Leuchtturm)", Type = ObjectiveType.ReachMarker, TargetId = "set_1" },
                new Objective { Description = "Nimm eine Szene von mind. 5 Sekunden auf [R]", Type = ObjectiveType.RecordTake, Value = 5f },
                new Objective { Description = "Wechsle in den Regiemodus [Tab] und erzeuge mind. 3 Einstellungen (z. B. Auto-Regie)", Type = ObjectiveType.CreateShots, Value = 3f },
                new Objective { Description = "Exportiere den Film", Type = ObjectiveType.ExportMovie },
            };
            m.Unlocks = new List<string> { "studio_props" };
            EditorUtility.SetDirty(m);
            if (!settings.Missions.Contains(m)) settings.Missions.Insert(0, m);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            if (WorldRoot.FindFirst<WorldRoot>() != null)
            {
                bool exists = false;
                foreach (var mk in WorldRoot.FindAll<MissionMarker>()) if (mk.Id == "set_1") exists = true;
                if (!exists) { var mk = WorldTools.AddMissionMarker(); mk.Id = "set_1"; mk.Radius = 6f; mk.name = "PMW_Marker_set_1"; }
            }
            Selection.activeObject = m;
            Debug.Log("[PMW] Beispielmission angelegt. Requisiten mit RequiredUnlock = 'studio_props' werden nach Abschluss freigeschaltet.");
        }
    }
}
