using System.IO;
using PMW.Actors;
using PMW.App;
using PMW.Media;
using PMW.World;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    public static class PMWPaths
    {
        public const string Root = "Assets/_Project";
        public const string Resources = Root + "/Resources";
        public const string Settings = Resources + "/PMWSettings.asset";
        public const string Data = Root + "/Data";
        public const string Characters = Data + "/Actors/Characters";
        public const string Vehicles = Data + "/Actors/Vehicles";
        public const string Animals = Data + "/Actors/Animals";
        public const string Interactions = Data + "/Interactions";
        public const string Interiors = Data + "/Interiors";
        public const string ActorCatalog = Data + "/Actors/ActorCatalog.asset";
        public const string Props = Data + "/Props";
        public const string PropCatalog = Data + "/Props/PropCatalog.asset";
        public const string AudioLibrary = Data + "/Audio/AudioLibrary.asset";
        public const string Environment = Data + "/Settings/EnvironmentSettings.asset";
        public const string Missions = Data + "/Gameplay";
        public const string NavMesh = Data + "/NavMesh";
        public const string Animations = Root + "/Art/Animations";
        public const string ClipSet = Animations + "/LocomotionClipSet.asset";
        public const string Controller = Animations + "/PMW_Humanoid.controller";
    }

    public static class PMWEditorUtil
    {
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            EnsureFolder(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        public static PMWSettings Settings(bool create = true)
        {
            var s = AssetDatabase.LoadAssetAtPath<PMWSettings>(PMWPaths.Settings);
            if (s != null || !create) return s;
            return CreateBaseAssets();
        }

        /// <summary>Creates PMWSettings and all catalogs it references (idempotent).</summary>
        public static PMWSettings CreateBaseAssets()
        {
            var s = LoadOrCreate<PMWSettings>(PMWPaths.Settings);
            if (s.Actors == null) s.Actors = LoadOrCreate<ActorCatalog>(PMWPaths.ActorCatalog);
            if (s.Props == null) s.Props = LoadOrCreate<PropCatalog>(PMWPaths.PropCatalog);
            if (s.Audio == null) s.Audio = LoadOrCreate<AudioLibrary>(PMWPaths.AudioLibrary);
            if (s.Environment == null) s.Environment = LoadOrCreate<EnvironmentSettings>(PMWPaths.Environment);
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PMWPaths.Controller);
            if (s.CharacterController == null && ctrl != null) s.CharacterController = ctrl;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            return s;
        }

        public static string MakeId(string name)
        {
            var n = name;
            foreach (var prefix in new[] { "SM_Chr_", "SM_Veh_", "SM_Prop_", "SM_Bld_", "SM_Env_", "SM_Generic_", "SM_", "PF_", "Character_" })
                if (n.StartsWith(prefix)) { n = n.Substring(prefix.Length); break; }
            return PMW.Core.PMWId.Sanitize(n).ToLowerInvariant();
        }

        public static string NiceName(string name)
        {
            var n = name;
            foreach (var prefix in new[] { "SM_Chr_", "SM_Veh_", "SM_Prop_", "SM_Bld_", "SM_Env_", "SM_Generic_", "SM_", "PF_", "Character_" })
                if (n.StartsWith(prefix)) { n = n.Substring(prefix.Length); break; }
            return n.Replace('_', ' ').Trim();
        }

        public static string[] PrefabsIn(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder)) return new string[0];
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            var paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++) paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            return paths;
        }

        public static void MarkSceneDirty()
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
