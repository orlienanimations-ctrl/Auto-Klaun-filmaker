using System.Collections.Generic;
using PMW.Life;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>Creates interaction template assets and applies interactions to scene objects (with Undo).</summary>
    public static class InteractionAssets
    {
        [MenuItem("PMW/Interaktionen/Vorlagen anlegen (Tür, Kühlschrank, Stift & Zettel, Streicheln)", priority = 10)]
        public static int CreateTemplateAssets()
        {
            var settings = PMWEditorUtil.CreateBaseAssets();
            PMWEditorUtil.EnsureFolder(PMWPaths.Interactions);
            int n = 0;
            foreach (var d in InteractionTemplates.CreateAll())
            {
                string path = $"{PMWPaths.Interactions}/{d.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<InteractionDefinition>(path);
                if (existing == null) { AssetDatabase.CreateAsset(d, path); existing = d; n++; }
                if (!settings.Interactions.Contains(existing)) settings.Interactions.Add(existing);
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PMW] {n} Interaktions-Vorlagen angelegt in {PMWPaths.Interactions}.");
            return n;
        }

        public static List<InteractionDefinition> AllDefinitions()
        {
            var list = new List<InteractionDefinition>();
            foreach (var g in AssetDatabase.FindAssets("t:InteractionDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<InteractionDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (d != null) list.Add(d);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Category + a.Label, b.Category + b.Label));
            return list;
        }

        public static InteractionDefinition Find(string id) => AllDefinitions().Find(d => d.Id == id);

        /// <summary>
        /// Assigns an interaction to a scene object. Known templates also equip the object (door states + hinge
        /// rotation, fridge contents, pen & note on a desk) so they work immediately.
        /// </summary>
        public static void ApplyToObject(GameObject go, InteractionDefinition def)
        {
            if (go == null || def == null) return;
            Undo.RegisterFullObjectHierarchyUndo(go, "PMW Interaktion zuweisen");
            if (def.Id.StartsWith("door_"))
            {
                var set = AllDefinitions().FindAll(d => d.Id.StartsWith("door_"));
                InteractionTemplates.SetupDoor(go, set.Count > 0 ? set : new List<InteractionDefinition> { def });
            }
            else if (def.Id == "fridge_take") InteractionTemplates.SetupFridge(go, def);
            else if (def.Id == "write_note") InteractionTemplates.SetupWritingDesk(go, def);
            else
            {
                var so = InteractionTemplates.EnsureSmartObject(go, SlotLayout.Front, 0.5f, go.name);
                if (!so.Interactions.Contains(def)) so.Interactions.Add(def);
            }
            foreach (var c in go.GetComponentsInChildren<Component>(true)) if (c != null) EditorUtility.SetDirty(c);
            if (go.GetComponentInChildren<Collider>() == null) PMW.World.PropService.EnsureCollider(go);
            PMWEditorUtil.MarkSceneDirty();
        }
    }
}
