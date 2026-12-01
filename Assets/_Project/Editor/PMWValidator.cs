using System.Collections.Generic;
using PMW.Actors;
using PMW.Media;
using PMW.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.EditorTools
{
    public enum Severity { Ok, Info, Warning, Error }

    public struct Finding
    {
        public Severity Severity;
        public string Message;
        public Object Context;
        public Finding(Severity s, string m, Object c = null) { Severity = s; Message = m; Context = c; }
    }

    /// <summary>Checks project + open scene for everything PMW needs. Menu: PMW > Projekt prüfen.</summary>
    public static class PMWValidator
    {
        [MenuItem("PMW/Projekt prüfen", priority = 100)]
        public static void RunAndLog()
        {
            int errors = 0, warnings = 0;
            foreach (var f in Run())
            {
                switch (f.Severity)
                {
                    case Severity.Error: errors++; Debug.LogError("[PMW] " + f.Message, f.Context); break;
                    case Severity.Warning: warnings++; Debug.LogWarning("[PMW] " + f.Message, f.Context); break;
                    default: Debug.Log("[PMW] " + f.Message, f.Context); break;
                }
            }
            Debug.Log($"[PMW] Prüfung beendet: {errors} Fehler, {warnings} Warnungen.");
        }

        public static List<Finding> Run()
        {
            var r = new List<Finding>();

            // Project settings
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                r.Add(new Finding(Severity.Warning, "Color Space ist nicht Linear (Project Settings > Player > Other)."));

            var s = PMWEditorUtil.Settings(false);
            if (s == null) { r.Add(new Finding(Severity.Error, "PMWSettings fehlt – Setup Wizard Schritt 1 ausführen.")); return r; }

            // Characters
            if (s.Actors == null || s.Actors.Characters.Count == 0) r.Add(new Finding(Severity.Error, "Keine Charaktere importiert.", s));
            else
            {
                foreach (var c in s.Actors.Characters)
                {
                    if (c == null) { r.Add(new Finding(Severity.Warning, "Leerer Eintrag im Actor Catalog.", s.Actors)); continue; }
                    if (c.ModelPrefab == null) { r.Add(new Finding(Severity.Error, $"Charakter '{c.name}' ohne Modell.", c)); continue; }
                    var anim = c.ModelPrefab.GetComponentInChildren<Animator>(true);
                    var avatar = c.AvatarOverride != null ? c.AvatarOverride : anim != null ? anim.avatar : null;
                    if (avatar == null || !avatar.isHuman)
                        r.Add(new Finding(Severity.Warning, $"Charakter '{c.Label}' hat kein Humanoid-Avatar (Setup Wizard → 'Rigs auf Humanoid').", c));
                    if (string.IsNullOrEmpty(c.Id)) r.Add(new Finding(Severity.Error, $"Charakter '{c.name}' ohne Id.", c));
                }
            }
            if (s.DefaultPlayer == null) r.Add(new Finding(Severity.Error, "Keine Standard-Spielfigur (PMWSettings > Default Player).", s));

            // Animator
            if (s.CharacterController == null) r.Add(new Finding(Severity.Error, "Kein Animator Controller (Setup Wizard Schritt 2).", s));
            else if (s.CharacterController is AnimatorController ac)
            {
                foreach (var st in ac.layers[0].stateMachine.states)
                    if (st.state.motion == null) r.Add(new Finding(Severity.Warning, $"Animator-State '{st.state.name}' hat keinen Clip.", ac));
                    else if (st.state.motion is BlendTree bt && bt.children.Length < 2)
                        r.Add(new Finding(Severity.Warning, "Locomotion hat weniger als 2 Clips (Idle/Walk/Run).", ac));
            }

            // Locomotion clips must loop, otherwise characters freeze after one cycle.
            var clipSet = AssetDatabase.LoadAssetAtPath<LocomotionClipSet>(PMWPaths.ClipSet);
            if (clipSet != null)
                foreach (var c in new[] { clipSet.Idle, clipSet.Walk, clipSet.Run, clipSet.Sit })
                    if (c != null && !c.isLooping)
                        r.Add(new Finding(Severity.Warning, $"Clip '{c.name}' ist nicht auf Loop gestellt (FBX auswählen → Animation → Loop Time).", c));

            // Vehicles / props / audio
            if (s.Actors != null)
                foreach (var v in s.Actors.Vehicles)
                    if (v != null && v.ModelPrefab == null) r.Add(new Finding(Severity.Error, $"Fahrzeug '{v.name}' ohne Modell.", v));
            if (s.Props == null || s.Props.Props.Count == 0) r.Add(new Finding(Severity.Info, "Keine Requisiten importiert (optional).", s));
            else foreach (var p in s.Props.Props) if (p != null && p.Prefab == null) r.Add(new Finding(Severity.Error, $"Requisite '{p.name}' ohne Prefab.", p));
            if (s.Audio != null)
                foreach (var e in s.Audio.Entries)
                {
                    if (e.Clip == null) { r.Add(new Finding(Severity.Warning, $"Audio '{e.Id}' ohne Clip.", s.Audio)); continue; }
                    if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(e.Clip)) is AudioImporter ai &&
                        ai.defaultSampleSettings.loadType != AudioClipLoadType.DecompressOnLoad)
                        r.Add(new Finding(Severity.Warning, $"Audio '{e.Id}': Load Type nicht 'Decompress On Load' → fehlt im Export.", e.Clip));
                }

            // Missions
            var ids = new HashSet<string>();
            foreach (var m in s.Missions)
            {
                if (m == null) continue;
                if (string.IsNullOrEmpty(m.Id) || !ids.Add(m.Id)) r.Add(new Finding(Severity.Error, $"Mission '{m.name}' ohne/mit doppelter Id.", m));
                foreach (var o in m.Objectives)
                    if (o.Type == PMW.Gameplay.ObjectiveType.ReachMarker && !MarkerExists(o.TargetId))
                        r.Add(new Finding(Severity.Warning, $"Mission '{m.Title}': Marker '{o.TargetId}' nicht in der offenen Szene.", m));
            }

            // Scene
            var scene = SceneManager.GetActiveScene();
            var root = WorldRoot.FindFirst<WorldRoot>();
            if (root == null) r.Add(new Finding(Severity.Error, $"Szene '{scene.name}' hat keinen WorldRoot (PMW > World > Aktuelle Szene vorbereiten)."));
            else
            {
                var sp = root.FindPlayerSpawn();
                if (sp == null) r.Add(new Finding(Severity.Error, "Kein Spawn Point in der Szene.", root));
                else if (!Physics.Raycast(sp.transform.position + Vector3.up * 2f, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore))
                    r.Add(new Finding(Severity.Error, "Unter dem Spawn Point ist kein Collider – die Figur fällt durch die Map (PMW > World > Collider ergänzen).", sp));
                var areas = WorldRoot.FindAll<NavArea>();
                if (areas.Count == 0) r.Add(new Finding(Severity.Warning, "Keine Nav Area – Statisten laufen nicht.", root));
                foreach (var a in areas) if (a.Data == null) r.Add(new Finding(Severity.Warning, $"Nav Area '{a.name}' nicht gebacken.", a));
                var env = WorldRoot.FindFirst<EnvironmentController>();
                if (env == null || env.Sun == null) r.Add(new Finding(Severity.Warning, "Kein Environment Controller / keine Sonne.", root));
                bool inBuild = false;
                foreach (var b in EditorBuildSettings.scenes) if (b.path == scene.path && b.enabled) inBuild = true;
                if (!inBuild) r.Add(new Finding(Severity.Warning, "Szene ist nicht in den Build Settings.", root));
                int cams = 0;
                foreach (var c in WorldRoot.FindAll<Camera>()) if (c.enabled && c.CompareTag("MainCamera")) cams++;
                if (cams > 1) r.Add(new Finding(Severity.Warning, "Mehr als eine 'MainCamera' in der Szene – PMW steuert nur eine.", root));
            }

            // Export
            if (PMW.Media.CaptureService.FindFfmpeg(s.FfmpegPath) == null)
                r.Add(new Finding(Severity.Info, "ffmpeg nicht gefunden – Export erzeugt Bildsequenzen statt MP4 (siehe Anleitung Export)."));

            if (r.Count == 0) r.Add(new Finding(Severity.Ok, "Alles bereit."));
            return r;
        }

        static bool MarkerExists(string id)
        {
            foreach (var m in WorldRoot.FindAll<PMW.Gameplay.MissionMarker>()) if (m.Id == id) return true;
            return false;
        }
    }
}
