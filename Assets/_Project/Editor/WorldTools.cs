using System.Collections.Generic;
using PMW.Gameplay;
using PMW.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.EditorTools
{
    /// <summary>Prepares an existing map scene (e.g. the San Andreas map) for PMW without modifying the map itself.</summary>
    public static class WorldTools
    {
        /// <summary>
        /// The point the Scene View looks at: first the surface hit by the view's centre ray, otherwise the ground
        /// below the Scene View pivot, otherwise the pivot itself (map without colliders yet).
        /// </summary>
        public static Vector3 SceneViewGroundPoint()
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv != null && sv.camera != null)
            {
                var t = sv.camera.transform;
                if (Physics.Raycast(t.position, t.forward, out var viewHit, 5000f, ~0, QueryTriggerInteraction.Ignore)) return viewHit.point;
            }
            Vector3 p = sv != null ? sv.pivot : Vector3.zero;
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 2000f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out hit, 2000f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }

        [MenuItem("PMW/World/1. Aktuelle Szene vorbereiten", priority = 0)]
        public static WorldRoot PrepareScene()
        {
            var root = WorldRoot.FindFirst<WorldRoot>();
            if (root == null)
            {
                var go = new GameObject("[PMW_World]");
                Undo.RegisterCreatedObjectUndo(go, "PMW World");
                root = go.AddComponent<WorldRoot>();
                root.WorldId = SceneManager.GetActiveScene().name;
            }

            var env = WorldRoot.FindFirst<EnvironmentController>();
            if (env == null) env = Undo.AddComponent<EnvironmentController>(root.gameObject);
            if (env.Settings == null) env.Settings = PMWEditorUtil.Settings().Environment;
            if (env.Sun == null)
            {
                Light sun = RenderSettings.sun;
                if (sun == null)
                    foreach (var l in WorldRoot.FindAll<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
                if (sun == null)
                {
                    var lg = new GameObject("Sun");
                    Undo.RegisterCreatedObjectUndo(lg, "PMW Sun");
                    sun = lg.AddComponent<Light>();
                    sun.type = LightType.Directional;
                    sun.shadows = LightShadows.Soft;
                    lg.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                }
                env.Sun = sun;
            }

            if (WorldRoot.FindFirst<SpawnPoint>() == null) AddSpawnPoint();
            AddSceneToBuild();
            PMWEditorUtil.MarkSceneDirty();
            Selection.activeObject = root.gameObject;
            Debug.Log("[PMW] Szene vorbereitet. Nächste Schritte: Collider prüfen, Nav Area backen, Spawn Point setzen.");
            return root;
        }

        [MenuItem("PMW/World/Spawn Point an Scene-View-Position", priority = 20)]
        public static SpawnPoint AddSpawnPoint()
        {
            var go = new GameObject("PMW_SpawnPoint");
            Undo.RegisterCreatedObjectUndo(go, "PMW Spawn");
            go.transform.position = SceneViewGroundPoint() + Vector3.up * 0.1f;
            var sp = go.AddComponent<SpawnPoint>();
            sp.IsPlayerStart = WorldRoot.FindAll<SpawnPoint>().Count <= 1;
            Selection.activeObject = go;
            PMWEditorUtil.MarkSceneDirty();
            return sp;
        }

        [MenuItem("PMW/World/Missions-Marker an Scene-View-Position", priority = 21)]
        public static MissionMarker AddMissionMarker()
        {
            var go = new GameObject("PMW_MissionMarker");
            Undo.RegisterCreatedObjectUndo(go, "PMW Marker");
            go.transform.position = SceneViewGroundPoint();
            var m = go.AddComponent<MissionMarker>();
            m.Id = "marker_" + (WorldRoot.FindAll<MissionMarker>().Count);
            Selection.activeObject = go;
            PMWEditorUtil.MarkSceneDirty();
            return m;
        }

        [MenuItem("PMW/World/Nav Area an Scene-View-Position", priority = 22)]
        public static NavArea AddNavArea()
        {
            var go = new GameObject("PMW_NavArea");
            Undo.RegisterCreatedObjectUndo(go, "PMW NavArea");
            go.transform.position = SceneViewGroundPoint();
            var area = go.AddComponent<NavArea>();
            Selection.activeObject = go;
            PMWEditorUtil.MarkSceneDirty();
            return area;
        }

        [MenuItem("PMW/World/Alle Nav Areas backen", priority = 23)]
        public static void BakeAllNavAreas()
        {
            var areas = WorldRoot.FindAll<NavArea>();
            if (areas.Count == 0) { Debug.LogWarning("[PMW] Keine Nav Area in der Szene."); return; }
            foreach (var a in areas) Bake(a);
        }

        public static void Bake(NavArea area)
        {
            EditorUtility.DisplayProgressBar("PMW NavMesh", "Backe " + area.name + " …", 0.5f);
            try
            {
                var data = area.Build();
                if (data == null) { Debug.LogError("[PMW] NavMesh-Bake fehlgeschlagen (keine Geometrie im Bereich?)."); return; }
                PMWEditorUtil.EnsureFolder(PMWPaths.NavMesh);
                string path = $"{PMWPaths.NavMesh}/{SceneManager.GetActiveScene().name}_{PMW.Core.PMWId.Sanitize(area.name)}_{PMW.Core.PMWId.New()}.asset";
                if (area.Data != null && AssetDatabase.Contains(area.Data)) path = AssetDatabase.GetAssetPath(area.Data);
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(data, path);
                area.Data = data;
                EditorUtility.SetDirty(area);
                area.AddData();
                PMWEditorUtil.MarkSceneDirty();
                Debug.Log("[PMW] NavMesh gebacken: " + path);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>
        /// Adds MeshColliders to all meshes under the selected roots (or the whole scene) that have no collider.
        /// Needed for imported city maps so characters/cars stand on the ground.
        /// </summary>
        [MenuItem("PMW/World/Collider ergänzen (Auswahl oder ganze Szene)", priority = 10)]
        public static void AddMissingColliders() => AddMissingColliders(0.25f);

        public static int AddMissingColliders(float minSize)
        {
            var roots = new List<GameObject>(Selection.gameObjects);
            if (roots.Count == 0) roots.AddRange(SceneManager.GetActiveScene().GetRootGameObjects());
            var filters = new List<MeshFilter>();
            foreach (var r in roots) filters.AddRange(r.GetComponentsInChildren<MeshFilter>(true));

            int added = 0;
            Undo.SetCurrentGroupName("PMW Collider");
            try
            {
                for (int i = 0; i < filters.Count; i++)
                {
                    var mf = filters[i];
                    if (i % 200 == 0 && EditorUtility.DisplayCancelableProgressBar("PMW Collider", mf.name, i / (float)filters.Count)) break;
                    if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
                    if (mf.GetComponentInParent<PMW.Actors.Actor>() != null) continue;
                    var rend = mf.GetComponent<Renderer>();
                    if (rend == null) continue;
                    var size = rend.bounds.size;
                    if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < minSize) continue;
                    var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    added++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            PMWEditorUtil.MarkSceneDirty();
            Debug.Log($"[PMW] {added} MeshCollider ergänzt.");
            return added;
        }

        [MenuItem("PMW/World/Szene zu Build Settings hinzufügen", priority = 30)]
        public static void AddSceneToBuild()
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogWarning("[PMW] Szene zuerst speichern."); return; }
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == scene.path) return;
            list.Add(new EditorBuildSettingsScene(scene.path, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[PMW] Szene zu Build Settings hinzugefügt: " + scene.path);
        }

        [MenuItem("PMW/World/Look-Volume hinzufügen (für Filmlooks)", priority = 40)]
        public static void AddLookSlot()
        {
            var env = WorldRoot.FindFirst<EnvironmentController>();
            if (env == null) { Debug.LogWarning("[PMW] Zuerst 'Aktuelle Szene vorbereiten'."); return; }
            var go = new GameObject("Look " + (env.Looks.Count + 1));
            Undo.RegisterCreatedObjectUndo(go, "PMW Look");
            go.transform.SetParent(env.transform, false);
            env.Looks.Add(go);
            EditorUtility.SetDirty(env);
            Selection.activeObject = go;
            Debug.Log("[PMW] Look-Objekt angelegt. Füge im Inspector 'Add Component > Volume' hinzu, setze 'Global' und wähle/erstelle ein Profil (z. B. Color Adjustments, Bloom, Vignette).");
        }
    }

    [CustomEditor(typeof(NavArea))]
    public sealed class NavAreaEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var area = (NavArea)target;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Bereich so groß wählen, dass er die Straßen abdeckt, in denen Statisten laufen sollen. " +
                                    "Sehr große Bereiche (> 600 m) dauern lange.", MessageType.Info);
            if (GUILayout.Button("NavMesh backen", GUILayout.Height(30))) WorldTools.Bake(area);
            if (area.Data == null) EditorGUILayout.HelpBox("Noch nicht gebacken.", MessageType.Warning);
        }
    }
}
