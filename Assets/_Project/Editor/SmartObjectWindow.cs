using System.Linq;
using PMW.Life;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>Small window: turn the selected scene objects into Smart Objects using one of the rules.</summary>
    public sealed class SmartObjectWindow : EditorWindow
    {
        int _rule;

        public static void Open() => GetWindow<SmartObjectWindow>("PMW Interaktionsobjekt").minSize = new Vector2(380, 220);

        void OnGUI()
        {
            var life = LifeTools.CurrentLife();
            if (life.Rules == null || life.Rules.Rules.Count == 0) { EditorGUILayout.HelpBox("Keine Regeln vorhanden (Leben-Assets anlegen).", MessageType.Warning); return; }
            var names = life.Rules.Rules.Select(r => r.Name).ToArray();
            EditorGUILayout.LabelField("Ausgewählte Objekte: " + Selection.gameObjects.Length, EditorStyles.boldLabel);
            _rule = EditorGUILayout.Popup("Typ", Mathf.Clamp(_rule, 0, names.Length - 1), names);
            var rule = life.Rules.Rules[_rule];
            EditorGUILayout.HelpBox("Aktivitäten: " + string.Join(", ", rule.Activities.Where(a => a != null).Select(a => a.Label)) +
                                    "\nAnordnung: " + rule.Layout + "\nVorne = lokale +Z-Achse des Objekts (blauer Pfeil).", MessageType.Info);
            GUI.enabled = Selection.gameObjects.Length > 0;
            if (GUILayout.Button("Auf Auswahl anwenden", GUILayout.Height(28)))
            {
                foreach (var go in Selection.gameObjects) LifeTools.ApplyUndoable(go, rule);
                PMWEditorUtil.MarkSceneDirty();
            }
            if (GUILayout.Button("Slots der Auswahl neu erzeugen"))
            {
                foreach (var go in Selection.gameObjects)
                {
                    var so = go.GetComponent<SmartObject>();
                    if (so == null) continue;
                    foreach (var slot in go.GetComponentsInChildren<SmartObjectSlot>()) Undo.DestroyObjectImmediate(slot.gameObject);
                    foreach (var slot in SmartObjectBuilder.CreateSlots(so, so.AutoLayout, so.AutoFrontDistance))
                        Undo.RegisterCreatedObjectUndo(slot.gameObject, "PMW Slot");
                }
                PMWEditorUtil.MarkSceneDirty();
            }
            GUI.enabled = true;
            EditorGUILayout.HelpBox("Tipp: Slots (blau = Sitz-/Standplatz, grün = Anlaufpunkt) lassen sich danach wie normale Objekte verschieben und drehen.", MessageType.None);
        }

        void OnSelectionChange() => Repaint();
    }
}
