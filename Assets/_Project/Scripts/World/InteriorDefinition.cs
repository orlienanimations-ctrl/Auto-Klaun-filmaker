using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// A walk-in interior (fertiger Innenraum or a room built with the Raum-Baukasten). Interiors are loaded away from
    /// the map, so your GTA-SA map stays untouched. Create: Assets → Create → PMW → Welt → Innenraum.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Welt/Innenraum", fileName = "Interior_New")]
    public sealed class InteriorDefinition : ScriptableObject
    {
        public string Id = "interior";
        public string DisplayName = "Innenraum";
        [Tooltip("Prefab des Innenraums (Boden, Wände, Möbel, Interaktionsobjekte).")]
        public GameObject Prefab;
        [Tooltip("Name des Kind-Objekts, an dem man beim Betreten erscheint (leer = Mitte des Prefabs). Am einfachsten: ein InteriorExit im Prefab, dessen Position wird genutzt.")]
        public string EntryPointName = "Eingang";
        [Tooltip("NavMesh für NPCs im Innenraum automatisch beim Laden bauen.")]
        public bool BuildNavMesh = true;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }
}
