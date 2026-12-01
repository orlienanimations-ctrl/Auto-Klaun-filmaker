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
        /// <summary>Concrete solution steps shown under the message.</summary>
        public string Fix;
        public Finding(Severity s, string m, Object c = null, string fix = null) { Severity = s; Message = m; Context = c; Fix = fix; }
        public string Full => string.IsNullOrEmpty(Fix) ? Message : Message + "\n→ Lösung: " + Fix;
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
                    case Severity.Error: errors++; Debug.LogError("[PMW] " + f.Full, f.Context); break;
                    case Severity.Warning: warnings++; Debug.LogWarning("[PMW] " + f.Full, f.Context); break;
                    default: Debug.Log("[PMW] " + f.Full, f.Context); break;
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
            if (s == null) { r.Add(new Finding(Severity.Error, "PMWSettings fehlt.", null, "PMW → Setup Wizard → Schritt 1 „Basis-Assets anlegen“ (oder PMW → Komplett-Einrichtung).")); return r; }

            // Characters
            if (s.Actors == null || s.Actors.Characters.Count == 0) r.Add(new Finding(Severity.Error, "Keine Charaktere importiert.", s, "Setup Wizard → Schritt 3: Synty-Charakter-Ordner wählen → „Charaktere importieren“."));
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
            if (s.DefaultPlayer == null) r.Add(new Finding(Severity.Error, "Keine Standard-Spielfigur.", s, "Setup Wizard → Schritt 3 → Feld „Standard-Spielfigur“ setzen."));

            // Animator
            if (s.CharacterController == null) r.Add(new Finding(Severity.Error, "Kein Animator Controller.", s, "Setup Wizard → Schritt 2: „Clip Set anlegen + Clips suchen“, dann „Animator Controller bauen“."));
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
                    r.Add(new Finding(Severity.Error, "Unter dem Spawn Point ist kein Collider – die Figur fällt durch die Map.", sp, "Map-Root in der Hierarchy markieren → PMW → World → Collider ergänzen. Oder den Spawn Point auf eine Fläche mit Collider setzen."));
                var areas = WorldRoot.FindAll<NavArea>();
                if (areas.Count == 0) r.Add(new Finding(Severity.Warning, "Keine Nav Area – NPCs können nicht navigieren, Interaktionen per Laufen funktionieren nicht.", root, "Scene View an den Spawn Point → PMW → World → Nav Area an Scene-View-Position → im Inspector „NavMesh backen“."));
                foreach (var a in areas) if (a.Data == null) r.Add(new Finding(Severity.Warning, $"Nav Area '{a.name}' nicht gebacken.", a, "Nav Area auswählen → Inspector → „NavMesh backen“ (oder PMW → World → Alle Nav Areas backen)."));
                var env = WorldRoot.FindFirst<EnvironmentController>();
                if (env == null || env.Sun == null) r.Add(new Finding(Severity.Warning, "Kein Environment Controller / keine Sonne.", root));
                bool inBuild = false;
                foreach (var b in EditorBuildSettings.scenes) if (b.path == scene.path && b.enabled) inBuild = true;
                if (!inBuild) r.Add(new Finding(Severity.Warning, "Szene ist nicht in den Build Settings.", root));
                int cams = 0;
                foreach (var c in WorldRoot.FindAll<Camera>()) if (c.enabled && c.CompareTag("MainCamera")) cams++;
                if (cams > 1) r.Add(new Finding(Severity.Warning, "Mehr als eine 'MainCamera' in der Szene – PMW steuert nur eine.", root));
            }

            // Life & interaction
            var lifeSettings = s.Life;
            if (lifeSettings == null)
                r.Add(new Finding(Severity.Warning, "Keine Leben-Einstellungen zugewiesen – es laufen die eingebauten Standardwerte (nicht im Inspector änderbar).", s,
                    "Setup Wizard → „Leben & Interaktion“ → „Leben-Assets anlegen“."));
            else
            {
                if (lifeSettings.Needs.Count == 0) r.Add(new Finding(Severity.Error, "LifeSettings enthält keine Bedürfnisse.", lifeSettings, "Bedürfnisse in LifeSettings → Needs eintragen oder Leben-Assets neu anlegen."));
                foreach (var act in lifeSettings.Activities)
                {
                    if (act == null) { r.Add(new Finding(Severity.Warning, "Leerer Eintrag in LifeSettings → Activities.", lifeSettings, "Eintrag entfernen.")); continue; }
                    foreach (var e in act.Effects)
                        if (lifeSettings.FindNeed(e.NeedId) == null)
                            r.Add(new Finding(Severity.Warning, $"Aktivität '{act.Label}' verweist auf unbekanntes Bedürfnis '{e.NeedId}'.", act, "Need Id im Effekt korrigieren (Ids stehen in den Bedürfnis-Assets)."));
                }
                if (lifeSettings.Rules != null)
                    foreach (var rule in lifeSettings.Rules.Rules)
                        if (rule != null && rule.Enabled && rule.Activities.Exists(x => x == null))
                            r.Add(new Finding(Severity.Warning, $"Regel '{rule.Name}' enthält leere Aktivitäten.", lifeSettings.Rules, "Leere Einträge in der Regel entfernen."));
            }
            if (clipSet != null)
            {
                if (clipSet.Lie == null) r.Add(new Finding(Severity.Info, "Kein Liegen/Schlafen-Clip – Figuren stehen beim Schlafen.", clipSet, "Clip Set → Lie zuweisen, dann „Animator Controller bauen“."));
                if (clipSet.Talk == null) r.Add(new Finding(Severity.Info, "Kein Gesprächs-Clip – Gespräche ohne Gestik.", clipSet, "Clip Set → Talk zuweisen, dann „Animator Controller bauen“."));
                if (clipSet.Use == null) r.Add(new Finding(Severity.Info, "Kein Benutzen-Clip (Kühlschrank, Herd …).", clipSet, "Clip Set → Use zuweisen, dann „Animator Controller bauen“."));
            }
            if (s.CharacterController is AnimatorController ac2)
            {
                bool hasAct = false;
                foreach (var p in ac2.parameters) if (p.name == "InActivity") hasAct = true;
                if (!hasAct) r.Add(new Finding(Severity.Error, "Der Animator Controller ist veraltet (keine Aktivitäts-Zustände) – Sitzen/Schlafen/Essen werden nicht animiert.", ac2,
                    "Setup Wizard → Schritt 2 → „Animator Controller bauen“."));
            }
            foreach (var so in WorldRoot.FindAll<PMW.Life.SmartObject>())
            {
                if (so.Activities.Count == 0) { r.Add(new Finding(Severity.Warning, $"Interaktionsobjekt '{so.name}' bietet keine Aktivitäten an.", so, "Im Inspector unter Activities mindestens eine Aktivität eintragen.")); continue; }
                foreach (var slot in so.GetComponentsInChildren<PMW.Life.SmartObjectSlot>())
                    if (!UnityEngine.AI.NavMesh.SamplePosition(slot.ApproachPosition, out _, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                        r.Add(new Finding(Severity.Warning, $"Anlaufpunkt von '{so.name}/{slot.name}' liegt nicht auf dem NavMesh – Figuren erreichen ihn nicht.", slot,
                            "Slot so verschieben, dass der grüne Punkt auf begehbarem Boden liegt, oder die Nav Area vergrößern und neu backen."));
            }
            var navSettings = UnityEngine.AI.NavMesh.GetSettingsByID(0);
            if (navSettings.agentRadius > 0.6f)
                r.Add(new Finding(Severity.Info, $"NavMesh-Agentenradius ist {navSettings.agentRadius:0.00} m – enge Türen/Gänge werden evtl. nicht begehbar.", null,
                    "Window → AI → Navigation → Agents → Humanoid → Radius 0.3–0.4, danach Nav Areas neu backen."));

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
