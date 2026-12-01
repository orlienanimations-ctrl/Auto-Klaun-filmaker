using System;
using System.Collections.Generic;
using PMW.World;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>
    /// One-click setup: runs the Setup Wizard steps in order and asks only where a decision changes your map.
    /// Every step is idempotent, so it can be run again after adding more Synty packs.
    /// </summary>
    public static class QuickSetup
    {
        [MenuItem("PMW/Komplett-Einrichtung (1 Klick)", priority = -99)]
        public static void Run()
        {
            var log = new List<string>();
            void Step(string name, Action a)
            {
                try { a(); log.Add("✓ " + name); }
                catch (Exception e) { log.Add("✗ " + name + ": " + e.Message); Debug.LogException(e); }
            }

            Step("Basis-Assets + Linear Color Space", () =>
            {
                PMWEditorUtil.CreateBaseAssets();
                if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            });

            Step("Leben-Assets (Bedürfnisse, Aktivitäten, Tagesablauf, Objektregeln)", () => LifeTools.CreateLifeAssets());

            var scan = SyntyScanner.Scan();
            log.Add("  " + scan.Summary);
            Step("Charaktere importieren", () => log.Add($"  {ContentImporter.ImportCharacters(scan.Characters, true)} Charaktere"));
            Step("Fahrzeuge importieren", () => log.Add($"  {ContentImporter.ImportVehicles(scan.Vehicles)} Fahrzeuge"));
            Step("Requisiten importieren", () => log.Add($"  {ContentImporter.ImportProps(scan.Props)} Requisiten"));
            Step("Tiere importieren", () => log.Add($"  {ContentImporter.ImportAnimals(scan.Animals)} Tiere"));
            Step("Interaktions-Vorlagen anlegen", () => log.Add($"  {InteractionAssets.CreateTemplateAssets()} Vorlagen"));

            Step("Animationen suchen + Animator Controller bauen", () =>
            {
                var clips = PMWEditorUtil.LoadOrCreate<LocomotionClipSet>(PMWPaths.ClipSet);
                int n = AnimatorBuilder.AutoAssign(clips);
                log.Add($"  {n} Clips zugeordnet (bitte im Clip Set prüfen)");
                AnimatorBuilder.Build(clips);
            });

            bool hasWorld = WorldRoot.FindFirst<WorldRoot>() != null;
            if (!hasWorld && EditorUtility.DisplayDialog("PMW Komplett-Einrichtung",
                    "Ist die aktuell geöffnete Szene deine Map (z. B. San Andreas)?\n\nDann wird sie für PMW vorbereitet " +
                    "(WorldRoot, Sonne, Spawn Point an der Scene-View-Position, Build Settings). Die Map selbst wird nicht verändert.",
                    "Ja, vorbereiten", "Nein, überspringen"))
            {
                Step("Szene vorbereiten", () => WorldTools.PrepareScene());
                hasWorld = true;
            }

            if (hasWorld)
            {
                if (EditorUtility.DisplayDialog("PMW Komplett-Einrichtung",
                        "MeshCollider für alle Meshes ohne Collider ergänzen?\n\nNötig, wenn die Map keine Collider hat (sonst fällt die Figur durch den Boden). " +
                        "Bestehende Collider bleiben unverändert. Rückgängig mit Strg+Z.",
                        "Collider ergänzen", "Überspringen"))
                    Step("Collider ergänzen", () => log.Add($"  {WorldTools.AddMissingColliders(0.25f)} Collider"));

                if (WorldRoot.FindAll<NavArea>().Count == 0 && EditorUtility.DisplayDialog("PMW Komplett-Einrichtung",
                        "Einen 300 × 300 m NavMesh-Bereich für Statisten um den Spawn Point anlegen und backen?\n(Kann einige Minuten dauern.)",
                        "Anlegen + backen", "Überspringen"))
                    Step("Nav Area anlegen + backen", () =>
                    {
                        var area = WorldTools.AddNavArea();
                        var root = WorldRoot.FindFirst<WorldRoot>();
                        if (root != null) area.transform.position = root.PlayerSpawnPose.position;
                        WorldTools.Bake(area);
                    });
            }

            var findings = PMWValidator.Run();
            int errors = findings.FindAll(f => f.Severity == Severity.Error).Count;
            int warnings = findings.FindAll(f => f.Severity == Severity.Warning).Count;
            foreach (var f in findings)
                if (f.Severity == Severity.Error) Debug.LogError("[PMW] " + f.Full, f.Context);
                else if (f.Severity == Severity.Warning) Debug.LogWarning("[PMW] " + f.Full, f.Context);
            log.Add($"Prüfung: {errors} Fehler, {warnings} Warnungen (Details in der Konsole / Setup Wizard Schritt 9)");

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log("[PMW] Komplett-Einrichtung:\n" + string.Join("\n", log));
            EditorUtility.DisplayDialog("PMW Komplett-Einrichtung", string.Join("\n", log), "OK");
            SetupWizard.Open();
        }
    }
}
