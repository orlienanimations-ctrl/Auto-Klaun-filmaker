using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace PMW.Installer
{
    /// <summary>
    /// Dependency-free installer: compiles even when the Input System package is missing
    /// (all other PMW assemblies are excluded until it is installed). Installs the package and
    /// switches Active Input Handling so the rest of PMW can compile.
    /// </summary>
    [InitializeOnLoad]
    public static class PMWInstaller
    {
        const string InputSystemPackage = "com.unity.inputsystem";
        const string AskedKey = "PMW.Installer.Asked";
        static AddRequest s_Request;

        static PMWInstaller()
        {
            EditorApplication.delayCall += AutoCheck;
        }

        static void AutoCheck()
        {
            if (HasInputSystem()) { EnsureInputHandling(false); return; }
            if (SessionState.GetBool(AskedKey, false)) return;
            SessionState.SetBool(AskedKey, true);
            if (EditorUtility.DisplayDialog("POLYGON MOVIE WORLD",
                    "Das Paket 'Input System' fehlt. Ohne es werden die PMW-Skripte nicht kompiliert.\n\nJetzt installieren?",
                    "Installieren", "Später"))
                InstallInputSystem();
        }

        public static bool HasInputSystem()
        {
            var manifest = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            return File.Exists(manifest) && File.ReadAllText(manifest).Contains("\"" + InputSystemPackage + "\"");
        }

        [MenuItem("PMW/Installer/1. Input System installieren", priority = 0)]
        public static void InstallInputSystem()
        {
            if (HasInputSystem()) { Debug.Log("[PMW] Input System ist bereits installiert."); EnsureInputHandling(true); return; }
            s_Request = Client.Add(InputSystemPackage);
            EditorApplication.update += Progress;
            Debug.Log("[PMW] Installiere Input System …");
        }

        static void Progress()
        {
            if (s_Request == null || !s_Request.IsCompleted) return;
            EditorApplication.update -= Progress;
            if (s_Request.Status == StatusCode.Success) Debug.Log("[PMW] Input System installiert: " + s_Request.Result.version);
            else Debug.LogError("[PMW] Installation fehlgeschlagen: " + s_Request.Error?.message);
            s_Request = null;
            EnsureInputHandling(true);
        }

        /// <summary>activeInputHandler: 0 = old Input Manager, 1 = Input System, 2 = both.</summary>
        [MenuItem("PMW/Installer/2. Input Handling prüfen", priority = 1)]
        public static void CheckInputHandling() => EnsureInputHandling(true);

        static void EnsureInputHandling(bool verbose)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null) return;
            if (prop.intValue == 0)
            {
                if (EditorUtility.DisplayDialog("POLYGON MOVIE WORLD",
                        "Active Input Handling steht auf 'Input Manager (Old)'. PMW benötigt das Input System.\n\nAuf 'Both' umstellen? (Unity startet neu)",
                        "Umstellen & Neustart", "Abbrechen"))
                {
                    prop.intValue = 2;
                    so.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    EditorApplication.OpenProject(Directory.GetCurrentDirectory());
                }
            }
            else if (verbose) Debug.Log("[PMW] Active Input Handling ist OK (" + (prop.intValue == 1 ? "Input System" : "Both") + ").");
        }
    }
}
