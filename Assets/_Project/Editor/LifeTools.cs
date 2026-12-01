using System.Collections.Generic;
using System.Linq;
using PMW.Life;
using PMW.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.EditorTools
{
    /// <summary>Editor tools for the life simulation and interactive objects.</summary>
    public static class LifeTools
    {
        public const string LifeFolder = PMWPaths.Data + "/Life";
        public const string TestScenePath = PMWPaths.Root + "/Scenes/Sandbox/PMW_Testszene.unity";

        // ---- Assets ---------------------------------------------------------------------------

        /// <summary>Writes the default needs, activities, routine and rules as editable assets (keeps existing ones).</summary>
        [MenuItem("PMW/Leben/Leben-Assets anlegen", priority = 0)]
        public static LifeSettings CreateLifeAssets()
        {
            var settings = PMWEditorUtil.CreateBaseAssets();
            if (settings.Life != null && AssetDatabase.Contains(settings.Life))
            {
                Debug.Log("[PMW] Leben-Assets existieren bereits: " + AssetDatabase.GetAssetPath(settings.Life));
                return settings.Life;
            }
            var c = LifeDefaults.Create();
            PMWEditorUtil.EnsureFolder(LifeFolder + "/Needs");
            PMWEditorUtil.EnsureFolder(LifeFolder + "/Activities");
            foreach (var n in c.Needs) CreateOrSkip(n, $"{LifeFolder}/Needs/{n.name}.asset");
            foreach (var a in c.Activities) CreateOrSkip(a, $"{LifeFolder}/Activities/{a.name}.asset");
            CreateOrSkip(c.Routine, $"{LifeFolder}/{c.Routine.name}.asset");
            CreateOrSkip(c.Rules, $"{LifeFolder}/{c.Rules.name}.asset");
            CreateOrSkip(c.Settings, $"{LifeFolder}/{c.Settings.name}.asset");
            settings.Life = c.Settings;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[PMW] Leben-Assets angelegt unter " + LifeFolder + " und in PMWSettings → Life eingetragen.");
            return c.Settings;
        }

        static void CreateOrSkip(Object o, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(o, path);
        }

        public static LifeSettings CurrentLife()
        {
            var s = PMWEditorUtil.Settings(false);
            return s != null && s.Life != null ? s.Life : LifeDefaults.Create().Settings;
        }

        // ---- Scene scan -----------------------------------------------------------------------

        public static List<(GameObject go, SmartObjectRule rule)> FindCandidates(IEnumerable<GameObject> roots = null)
        {
            var life = CurrentLife();
            var result = new List<(GameObject, SmartObjectRule)>();
            if (life.Rules == null) return result;
            IEnumerable<MeshFilter> filters = roots == null
                ? WorldRoot.FindAll<MeshFilter>()
                : roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true));
            foreach (var mf in filters)
            {
                var go = mf.gameObject;
                if (go.GetComponentInParent<PMW.Actors.Actor>() != null || go.GetComponentInParent<SmartObject>() != null) continue;
                var rule = life.Rules.Find(go.name);
                if (rule != null && rule.Activities.Count > 0) result.Add((go, rule));
            }
            return result;
        }

        [MenuItem("PMW/Leben/Interaktionsobjekte in Szene finden (Vorschau)", priority = 20)]
        public static string PreviewScene()
        {
            var found = FindCandidates();
            var groups = found.GroupBy(f => f.rule.Name).Select(g => $"{g.Key}: {g.Count()}").ToList();
            string text = found.Count == 0
                ? "Keine passenden Objekte gefunden. (Regeln: LifeSettings → Rules)"
                : $"{found.Count} Objekte würden interaktiv: " + string.Join(", ", groups);
            Debug.Log("[PMW] " + text + "\nHinweis: Zur Laufzeit passiert das automatisch, ohne die Szene zu ändern.");
            return text;
        }

        [MenuItem("PMW/Leben/Interaktionsobjekte in Szene dauerhaft anlegen …", priority = 21)]
        public static void ApplyToScene()
        {
            var found = FindCandidates();
            if (found.Count == 0) { EditorUtility.DisplayDialog("PMW", "Keine passenden Objekte gefunden.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("PMW – Szene verändern?",
                    $"{found.Count} Objekte erhalten eine SmartObject-Komponente mit Interaktionspunkten.\n\n" +
                    "Das ändert die geöffnete Szene (rückgängig mit Strg/Cmd+Z). Nötig ist es nicht: Zur Laufzeit erkennt PMW " +
                    "diese Objekte automatisch. Dauerhaft anlegen lohnt sich, wenn du Punkte von Hand nachjustieren willst.",
                    "Anlegen", "Abbrechen")) return;
            Undo.SetCurrentGroupName("PMW Interaktionsobjekte");
            int n = 0;
            foreach (var (go, rule) in found) { ApplyUndoable(go, rule); n++; }
            PMWEditorUtil.MarkSceneDirty();
            Debug.Log($"[PMW] {n} Interaktionsobjekte angelegt.");
        }

        /// <summary>Adds a SmartObject + generated slots with Undo support.</summary>
        public static SmartObject ApplyUndoable(GameObject go, SmartObjectRule rule)
        {
            var so = go.GetComponent<SmartObject>();
            if (so == null) so = Undo.AddComponent<SmartObject>(go);
            Undo.RecordObject(so, "PMW SmartObject");
            foreach (var a in rule.Activities) if (a != null && !so.Activities.Contains(a)) so.Activities.Add(a);
            so.AutoLayout = rule.Layout;
            so.AutoFrontDistance = rule.FrontDistance;
            if (string.IsNullOrEmpty(so.DisplayName)) so.DisplayName = rule.Name;
            if (string.IsNullOrEmpty(so.Id)) so.Id = "so_" + PMW.Core.PMWId.New();
            if (go.GetComponentsInChildren<SmartObjectSlot>().Length == 0)
                foreach (var slot in SmartObjectBuilder.CreateSlots(so, rule.Layout, rule.FrontDistance))
                    Undo.RegisterCreatedObjectUndo(slot.gameObject, "PMW Slot");
            if (rule.Activities.Exists(a => a != null && a.Id == "door") && go.GetComponent<DoorBehaviour>() == null)
                Undo.AddComponent<DoorBehaviour>(go);
            if (go.GetComponentInChildren<Collider>() == null) PropService.EnsureCollider(go);
            EditorUtility.SetDirty(so);
            return so;
        }

        [MenuItem("PMW/Leben/Interaktionsobjekt aus Auswahl …", priority = 22)]
        public static void OpenSmartObjectWindow() => SmartObjectWindow.Open();

        // ---- Test scene -----------------------------------------------------------------------

        static readonly (string rule, string fallbackName, Vector3 pos, float yaw, Vector3 size)[] TestFurniture =
        {
            ("Stuhl / Sessel", "Test_Chair", new Vector3(-6f, 0f, 8f), 180f, new Vector3(0.6f, 0.9f, 0.6f)),
            ("Stuhl / Sessel", "Test_Chair_2", new Vector3(-4.5f, 0f, 8f), 180f, new Vector3(0.6f, 0.9f, 0.6f)),
            ("Sofa / Bank", "Test_Sofa", new Vector3(0f, 0f, 10f), 180f, new Vector3(2.2f, 0.8f, 0.9f)),
            ("Bett", "Test_Bed", new Vector3(7f, 0f, 10f), 180f, new Vector3(1.6f, 0.55f, 2.1f)),
            ("Kühlschrank", "Test_Fridge", new Vector3(-10f, 0f, 2f), 90f, new Vector3(0.8f, 1.9f, 0.7f)),
            ("Herd / Küche", "Test_Stove", new Vector3(-10f, 0f, -1f), 90f, new Vector3(0.8f, 0.9f, 0.7f)),
            ("Waschbecken", "Test_Sink", new Vector3(10f, 0f, 2f), -90f, new Vector3(0.6f, 0.9f, 0.5f)),
            ("Fernseher", "Test_TV", new Vector3(0f, 0f, 14f), 180f, new Vector3(1.4f, 1.2f, 0.3f)),
            ("Sofa / Bank", "Test_Bench", new Vector3(5f, 0f, -8f), 0f, new Vector3(1.8f, 0.5f, 0.5f)),
        };

        /// <summary>
        /// Creates a separate small test scene (does not touch your map) with ground, walls, furniture (Synty props
        /// if found, otherwise boxes), Smart Objects, spawn point and a baked NavMesh – for a first function test.
        /// </summary>
        [MenuItem("PMW/Test/Testszene erstellen (eigene Szene, Map bleibt unberührt)", priority = 0)]
        public static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PMWEditorUtil.CreateBaseAssets();
            var life = CurrentLife();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Boden";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.isStatic = true;

            void Wall(string n, Vector3 p, Vector3 s)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = n; w.transform.position = p + Vector3.up * s.y * 0.5f; w.transform.localScale = s; w.isStatic = true;
            }
            Wall("Wand_Nord", new Vector3(0f, 0f, 16f), new Vector3(24f, 3f, 0.3f));
            Wall("Wand_West", new Vector3(-12f, 0f, 6f), new Vector3(0.3f, 3f, 20f));
            Wall("Wand_Ost", new Vector3(12f, 0f, 6f), new Vector3(0.3f, 3f, 20f));
            Wall("Hindernis_1", new Vector3(-3f, 0f, -4f), new Vector3(4f, 2f, 0.4f));
            Wall("Hindernis_2", new Vector3(4f, 0f, 2f), new Vector3(0.4f, 2f, 4f));

            var root = new GameObject("[PMW_World]");
            var wr = root.AddComponent<WorldRoot>();
            wr.WorldId = "PMW_Testszene";
            wr.MenuOrbitRadius = 25f;
            wr.MenuOrbitHeight = 14f;
            var env = root.AddComponent<EnvironmentController>();
            env.Settings = PMWEditorUtil.Settings().Environment;
            foreach (var l in WorldRoot.FindAll<Light>()) if (l.type == LightType.Directional) env.Sun = l;
            var sp = new GameObject("PMW_SpawnPoint").AddComponent<SpawnPoint>();
            sp.transform.position = new Vector3(0f, 0.05f, -2f);
            sp.IsPlayerStart = true;

            var furnitureRoot = new GameObject("Einrichtung").transform;
            int synty = 0;
            foreach (var f in TestFurniture)
            {
                var rule = life.Rules != null ? life.Rules.Rules.Find(r => r.Name == f.rule) : null;
                GameObject go = InstantiateSyntyFor(rule);
                if (go != null) synty++;
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = f.fallbackName;
                    go.transform.localScale = f.size;
                    // Pivot at the floor: wrap the cube so slots are generated at ground level.
                    var holder = new GameObject(f.fallbackName);
                    go.transform.SetParent(holder.transform, false);
                    go.transform.localPosition = new Vector3(0f, f.size.y * 0.5f, 0f);
                    go.name = f.fallbackName + "_Mesh";
                    go = holder;
                }
                go.transform.SetParent(furnitureRoot, true);
                go.transform.SetPositionAndRotation(f.pos, Quaternion.Euler(0f, f.yaw, 0f));
                if (rule != null) ApplyTestSmartObject(go, rule);
            }

            var area = new GameObject("PMW_NavArea").AddComponent<NavArea>();
            area.Size = new Vector3(80f, 20f, 80f);

            PMWEditorUtil.EnsureFolder(System.IO.Path.GetDirectoryName(TestScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, TestScenePath);
            Physics.SyncTransforms();
            WorldTools.Bake(area);
            EditorSceneManager.SaveScene(scene, TestScenePath);
            Selection.activeObject = root;
            EditorUtility.DisplayDialog("PMW Testszene",
                $"Testszene gespeichert: {TestScenePath}\n\n{TestFurniture.Length} Möbel ({synty} davon aus deinen Synty-Paketen), Wände, Spawn Point und NavMesh.\n\n" +
                "Jetzt Play drücken → Neuer Film → Erstellen. Ablauf siehe docs/TESTVERSION.md.", "OK");
        }

        static GameObject InstantiateSyntyFor(SmartObjectRule rule)
        {
            if (rule == null) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = path.ToLowerInvariant();
                if (path.StartsWith(PMWPaths.Root + "/") || !(lower.Contains("polygon") || lower.Contains("synty"))) continue;
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!rule.Matches(file)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponentInChildren<MeshFilter>(true) == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                PropService.EnsureCollider(go);
                return go;
            }
            return null;
        }

        /// <summary>SmartObject on the object whose mesh bounds represent the furniture (root for wrapped cubes).</summary>
        static void ApplyTestSmartObject(GameObject go, SmartObjectRule rule)
        {
            var so = go.GetComponent<SmartObject>();
            if (so == null) so = go.AddComponent<SmartObject>();
            foreach (var a in rule.Activities) if (a != null && !so.Activities.Contains(a)) so.Activities.Add(a);
            so.DisplayName = rule.Name;
            so.Id = "so_" + go.name.ToLowerInvariant();
            so.AutoLayout = rule.Layout;
            so.AutoFrontDistance = rule.FrontDistance;
            SmartObjectBuilder.CreateSlots(so, rule.Layout, rule.FrontDistance);
        }
    }
}
