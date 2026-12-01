using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    public enum SlotLayout
    {
        [Tooltip("Ein Sitzplatz in der Objektmitte (Stuhl, Sessel).")] Seat = 0,
        [Tooltip("Mehrere Sitzplätze nebeneinander (Sofa, Bank).")] Bench = 1,
        [Tooltip("Liegeplatz oben auf dem Objekt (Bett).")] Bed = 2,
        [Tooltip("Ein Stehplatz vor dem Objekt (Kühlschrank, Herd, Waschbecken, Tür).")] Front = 3,
        [Tooltip("Stehplätze an allen vier Seiten (Tisch, Theke).")] Around = 4,
    }

    [Serializable]
    public sealed class SmartObjectRule
    {
        public string Name = "Regel";
        public bool Enabled = true;
        [Tooltip("Ein Objekt passt, wenn sein Name eines dieser Wörter enthält (Groß/Klein egal).")]
        public List<string> Keywords = new List<string>();
        [Tooltip("Objekte, deren Name eines dieser Wörter enthält, werden ausgelassen (z. B. lod, broken).")]
        public List<string> Exclude = new List<string>();
        public List<ActivityDefinition> Activities = new List<ActivityDefinition>();
        public SlotLayout Layout = SlotLayout.Front;
        [Tooltip("Abstand des Stehplatzes vor dem Objekt (m), z. B. 2 für Fernseher.")]
        public float FrontDistance = 0.45f;

        public bool Matches(string objectName)
        {
            if (!Enabled || string.IsNullOrEmpty(objectName)) return false;
            string n = objectName.ToLowerInvariant();
            foreach (var x in Exclude) if (!string.IsNullOrEmpty(x) && n.Contains(x.ToLowerInvariant())) return false;
            foreach (var k in Keywords) if (!string.IsNullOrEmpty(k) && n.Contains(k.ToLowerInvariant())) return true;
            return false;
        }
    }

    /// <summary>
    /// Name-based rules that turn ordinary objects (your map, Synty props) into interactive Smart Objects at
    /// runtime – the scene file itself is not modified. Create: Assets → Create → PMW → Leben → Smart Object Regeln.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Smart Object Regeln", fileName = "SmartObjectRules")]
    public sealed class SmartObjectRules : ScriptableObject
    {
        public List<SmartObjectRule> Rules = new List<SmartObjectRule>();

        public SmartObjectRule Find(string objectName)
        {
            foreach (var r in Rules) if (r != null && r.Matches(objectName)) return r;
            return null;
        }
    }
}
