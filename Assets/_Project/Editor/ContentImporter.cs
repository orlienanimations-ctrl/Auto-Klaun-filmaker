using System.Collections.Generic;
using System.IO;
using PMW.Actors;
using PMW.Media;
using PMW.World;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>Turns Synty prefabs / audio clips into PMW definitions and registers them in the catalogs.</summary>
    public static class ContentImporter
    {
        // ---- Characters -----------------------------------------------------------------------

        public static int ImportCharacters(IEnumerable<string> prefabPaths, bool fixHumanoid)
        {
            var settings = PMWEditorUtil.Settings();
            PMWEditorUtil.EnsureFolder(PMWPaths.Characters);
            int n = 0;
            foreach (var path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                if (prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue; // not a character
                if (fixHumanoid) EnsureHumanoid(prefab);

                string id = PMWEditorUtil.MakeId(prefab.name);
                string assetPath = $"{PMWPaths.Characters}/CharacterDefinition_{id}.asset";
                var def = PMWEditorUtil.LoadOrCreate<CharacterDefinition>(assetPath);
                def.Id = id;
                if (string.IsNullOrEmpty(def.DisplayName)) def.DisplayName = PMWEditorUtil.NiceName(prefab.name);
                def.ModelPrefab = prefab;
                if (def.AvatarOverride == null)
                {
                    var anim = prefab.GetComponentInChildren<Animator>(true);
                    if (anim == null || anim.avatar == null) def.AvatarOverride = FindAvatar(prefab);
                }
                EditorUtility.SetDirty(def);
                if (!settings.Actors.Characters.Contains(def)) settings.Actors.Characters.Add(def);
                if (settings.DefaultPlayer == null) settings.DefaultPlayer = def;
                n++;
            }
            EditorUtility.SetDirty(settings.Actors);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return n;
        }

        /// <summary>Sets the source FBX of a character prefab to Humanoid so shared humanoid animations play on it.</summary>
        public static bool EnsureHumanoid(GameObject prefab)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(prefab);
            string modelPath = AssetDatabase.GetAssetPath(src != null ? src : prefab);
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter mi))
            {
                // Prefab wraps a model: look at the first skinned mesh's source asset.
                var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                modelPath = smr != null && smr.sharedMesh != null ? AssetDatabase.GetAssetPath(smr.sharedMesh) : null;
                mi = string.IsNullOrEmpty(modelPath) ? null : AssetImporter.GetAtPath(modelPath) as ModelImporter;
            }
            if (mi == null) return false;
            if (mi.animationType == ModelImporterAnimationType.Human) return true;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.SaveAndReimport();
            Debug.Log("[PMW] Rig auf Humanoid gesetzt: " + modelPath);
            return true;
        }

        static Avatar FindAvatar(GameObject prefab)
        {
            var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null || smr.sharedMesh == null) return null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(smr.sharedMesh)))
                if (o is Avatar av && av.isHuman) return av;
            return null;
        }

        // ---- Vehicles ------------------------------------------------------------------------

        public static int ImportVehicles(IEnumerable<string> prefabPaths)
        {
            var settings = PMWEditorUtil.Settings();
            PMWEditorUtil.EnsureFolder(PMWPaths.Vehicles);
            int n = 0;
            foreach (var path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponentInChildren<Renderer>(true) == null) continue;
                string id = PMWEditorUtil.MakeId(prefab.name);
                var def = PMWEditorUtil.LoadOrCreate<VehicleDefinition>($"{PMWPaths.Vehicles}/VehicleDefinition_{id}.asset");
                def.Id = id;
                if (string.IsNullOrEmpty(def.DisplayName)) def.DisplayName = PMWEditorUtil.NiceName(prefab.name);
                def.ModelPrefab = prefab;
                EditorUtility.SetDirty(def);
                if (!settings.Actors.Vehicles.Contains(def)) settings.Actors.Vehicles.Add(def);
                n++;
            }
            EditorUtility.SetDirty(settings.Actors);
            AssetDatabase.SaveAssets();
            return n;
        }

        // ---- Animals ---------------------------------------------------------------------------

        public static int ImportAnimals(IEnumerable<string> prefabPaths)
        {
            var settings = PMWEditorUtil.Settings();
            PMWEditorUtil.EnsureFolder(PMWPaths.Animals);
            int n = 0;
            foreach (var path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponentInChildren<Renderer>(true) == null) continue;
                string id = PMWEditorUtil.MakeId(prefab.name);
                var def = PMWEditorUtil.LoadOrCreate<AnimalDefinition>($"{PMWPaths.Animals}/AnimalDefinition_{id}.asset");
                def.Id = id;
                if (string.IsNullOrEmpty(def.DisplayName)) def.DisplayName = PMWEditorUtil.NiceName(prefab.name);
                def.ModelPrefab = prefab;
                if (def.Controller == null)
                {
                    var anim = prefab.GetComponentInChildren<Animator>(true);
                    if (anim != null) def.Controller = anim.runtimeAnimatorController;
                }
                EditorUtility.SetDirty(def);
                if (!settings.Actors.Animals.Contains(def)) settings.Actors.Animals.Add(def);
                n++;
            }
            EditorUtility.SetDirty(settings.Actors);
            AssetDatabase.SaveAssets();
            return n;
        }

        // ---- Classification (Content Manager drag & drop) ------------------------------------

        public enum ContentKind { Charakter, Fahrzeug, Tier, Requisite, Audio, Animation, Innenraum, Interaktionsobjekt, Gebaeudeeingang, Spawnpunkt, Ignorieren }

        static readonly string[] AnimalWords = { "animal", "dog", "cat", "horse", "cow", "pig", "bird", "deer", "wolf", "fox", "chicken", "sheep", "rabbit", "bear", "duck", "goat", "rat", "tier", "hund", "katze", "pferd", "kuh", "vogel" };

        public static ContentKind Classify(Object o)
        {
            if (o is AudioClip) return ContentKind.Audio;
            if (o is AnimationClip) return ContentKind.Animation;
            if (!(o is GameObject go)) return ContentKind.Ignorieren;
            if (!EditorUtility.IsPersistent(go)) return ContentKind.Interaktionsobjekt; // dragged from the Hierarchy
            string path = AssetDatabase.GetAssetPath(go).ToLowerInvariant();
            string n = go.name.ToLowerInvariant();
            bool skinned = go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
            if (skinned && System.Array.Exists(AnimalWords, w => n.Contains(w) || path.Contains("/" + w)))
                return ContentKind.Tier;
            if (skinned && (n.StartsWith("sm_chr_") || n.StartsWith("character_") || path.Contains("/characters/") || path.Contains("/chars/")))
                return ContentKind.Charakter;
            if (n.StartsWith("sm_veh_") || path.Contains("/vehicles/") || n.Contains("car") || n.Contains("truck") || n.Contains("bike"))
                return ContentKind.Fahrzeug;
            if (skinned) return ContentKind.Charakter;
            if (path.Contains("/interiors/") || n.Contains("interior") || n.Contains("room")) return ContentKind.Innenraum;
            return ContentKind.Requisite;
        }

        // ---- Props ---------------------------------------------------------------------------

        public static int ImportProps(IEnumerable<string> prefabPaths)
        {
            var settings = PMWEditorUtil.Settings();
            PMWEditorUtil.EnsureFolder(PMWPaths.Props);
            int n = 0;
            var list = new List<string>(prefabPaths);
            try
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var path = list[i];
                    if (i % 20 == 0 && EditorUtility.DisplayCancelableProgressBar("PMW Requisiten", path, i / (float)list.Count)) break;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null || prefab.GetComponentInChildren<Renderer>(true) == null) continue;
                    string id = PMWEditorUtil.MakeId(prefab.name);
                    var def = PMWEditorUtil.LoadOrCreate<PropDefinition>($"{PMWPaths.Props}/PropDefinition_{id}.asset");
                    def.Id = id;
                    if (string.IsNullOrEmpty(def.DisplayName)) def.DisplayName = PMWEditorUtil.NiceName(prefab.name);
                    def.Prefab = prefab;
                    def.Category = CategoryFor(prefab.name, path);
                    EditorUtility.SetDirty(def);
                    if (!settings.Props.Props.Contains(def)) settings.Props.Props.Add(def);
                    n++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            EditorUtility.SetDirty(settings.Props);
            AssetDatabase.SaveAssets();
            return n;
        }

        static string CategoryFor(string name, string path)
        {
            if (name.StartsWith("SM_Bld_")) return "Gebäude";
            if (name.StartsWith("SM_Env_")) return "Umgebung";
            if (name.StartsWith("SM_Veh_")) return "Fahrzeuge";
            if (name.StartsWith("SM_Wep_")) return "Waffen";
            if (name.StartsWith("SM_Prop_")) return "Requisiten";
            var dir = Path.GetFileName(Path.GetDirectoryName(path));
            return string.IsNullOrEmpty(dir) ? "Allgemein" : dir;
        }

        // ---- Audio ---------------------------------------------------------------------------

        public static int ImportAudio(IEnumerable<AudioClip> clips)
        {
            var settings = PMWEditorUtil.Settings();
            int n = 0;
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                var path = AssetDatabase.GetAssetPath(clip);
                FixAudioImport(path);
                string id = PMWEditorUtil.MakeId(clip.name);
                var entry = settings.Audio.Find(id);
                if (entry == null)
                {
                    entry = new AudioEntry { Id = id, DisplayName = PMWEditorUtil.NiceName(clip.name) };
                    settings.Audio.Entries.Add(entry);
                }
                entry.Clip = clip;
                entry.Category = AudioCategoryFor(path);
                n++;
            }
            EditorUtility.SetDirty(settings.Audio);
            AssetDatabase.SaveAssets();
            return n;
        }

        static AudioCategory AudioCategoryFor(string path)
        {
            var p = path.ToLowerInvariant();
            if (p.Contains("music") || p.Contains("musik")) return AudioCategory.Music;
            if (p.Contains("voice") || p.Contains("dialog") || p.Contains("vo_")) return AudioCategory.Dialogue;
            if (p.Contains("amb")) return AudioCategory.Ambience;
            return AudioCategory.Sfx;
        }

        /// <summary>Export mixdown reads samples → clips must be decompressed on load.</summary>
        public static bool FixAudioImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter imp)) return false;
            var s = imp.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.DecompressOnLoad && !imp.loadInBackground) return false;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            imp.defaultSampleSettings = s;
            imp.loadInBackground = false;
            imp.SaveAndReimport();
            return true;
        }

        // ---- Menu shortcuts (Project window selection) ----------------------------------------

        static IEnumerable<string> SelectedPrefabPaths()
        {
            foreach (var o in Selection.objects)
            {
                var p = AssetDatabase.GetAssetPath(o);
                if (string.IsNullOrEmpty(p)) continue;
                if (AssetDatabase.IsValidFolder(p)) { foreach (var x in PMWEditorUtil.PrefabsIn(p)) yield return x; }
                else if (o is GameObject) yield return p;
            }
        }

        [MenuItem("PMW/Content/Charaktere aus Auswahl erstellen")]
        static void MenuCharacters() => Debug.Log($"[PMW] {ImportCharacters(SelectedPrefabPaths(), true)} Charaktere importiert.");

        [MenuItem("PMW/Content/Fahrzeuge aus Auswahl erstellen")]
        static void MenuVehicles() => Debug.Log($"[PMW] {ImportVehicles(SelectedPrefabPaths())} Fahrzeuge importiert.");

        [MenuItem("PMW/Content/Requisiten aus Auswahl erstellen")]
        static void MenuProps() => Debug.Log($"[PMW] {ImportProps(SelectedPrefabPaths())} Requisiten importiert.");

        [MenuItem("PMW/Content/Audio aus Auswahl zur Library")]
        static void MenuAudio()
        {
            var clips = new List<AudioClip>();
            foreach (var o in Selection.objects)
            {
                var p = AssetDatabase.GetAssetPath(o);
                if (AssetDatabase.IsValidFolder(p))
                    foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { p }))
                        clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
                else if (o is AudioClip c) clips.Add(c);
            }
            Debug.Log($"[PMW] {ImportAudio(clips)} Audio-Clips importiert.");
        }
    }
}
