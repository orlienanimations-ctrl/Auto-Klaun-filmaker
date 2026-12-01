using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// Pieces for the Raum-Baukasten (e.g. from a Synty modular building pack). Each wall piece spans one tile along
    /// its local +X axis; floors cover one tile. Adjust the offsets if a pack uses different pivots.
    /// Create: Assets → Create → PMW → Welt → Baukasten.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Welt/Baukasten", fileName = "ModularKit_New")]
    public sealed class ModularKit : ScriptableObject
    {
        [Tooltip("Kantenlänge eines Rasterfelds in Metern (Synty-Bausätze oft 2,5 oder 5).")]
        public float TileSize = 2.5f;
        public GameObject Floor;
        public GameObject Ceiling;
        public GameObject Wall;
        public GameObject WallDoor;
        public GameObject WallWindow;
        [Tooltip("Höhe der Wand (für die Decke).")]
        public float WallHeight = 3f;
        [Tooltip("Pivot der Teile liegt in der Mitte des Felds (sonst an der Ecke).")]
        public bool PivotCentered;
        [Tooltip("Zusätzliche Drehung aller Wandteile, falls sie im Paket anders ausgerichtet sind.")]
        public float WallYawOffset;
    }
}
