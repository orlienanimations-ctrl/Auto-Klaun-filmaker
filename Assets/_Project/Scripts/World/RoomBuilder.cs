using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// Builds a rectangular room from a ModularKit. Each side is described by a pattern string with one letter per
    /// tile: W = Wand, D = Tür, F = Fenster, - = offen. Example: width 4, north "WDWW".
    /// </summary>
    public static class RoomBuilder
    {
        /// <summary>How pieces are created (the editor replaces this to keep prefab links).</summary>
        public static System.Func<GameObject, Transform, GameObject> Instantiate = (prefab, parent) => Object.Instantiate(prefab, parent);

        public static GameObject Build(ModularKit kit, string name, int width, int depth, string north, string south, string east, string west, bool ceiling, bool addExit)
        {
            var root = new GameObject(string.IsNullOrEmpty(name) ? "Raum" : name);
            if (kit == null) return root;
            float s = kit.TileSize;
            float c = kit.PivotCentered ? s * 0.5f : 0f;
            for (int x = 0; x < width; x++)
                for (int z = 0; z < depth; z++)
                {
                    Place(kit.Floor, root.transform, new Vector3(x * s + c, 0f, z * s + c), 0f, "Boden");
                    if (ceiling) Place(kit.Ceiling != null ? kit.Ceiling : kit.Floor, root.transform, new Vector3(x * s + c, kit.WallHeight, z * s + c), 0f, "Decke");
                }
            // walls: south along +X at z=0, north along +X at z=depth, west along +Z at x=0, east along +Z at x=width
            Side(kit, root.transform, south, width, i => new Vector3(i * s + c, 0f, 0f), 0f, "Süd");
            Side(kit, root.transform, north, width, i => new Vector3(i * s + c, 0f, depth * s), 0f, "Nord");
            Side(kit, root.transform, west, depth, i => new Vector3(0f, 0f, i * s + c), -90f, "West");
            Side(kit, root.transform, east, depth, i => new Vector3(width * s, 0f, i * s + c), -90f, "Ost");

            if (addExit)
            {
                // Exit at the first door found (south side preferred), facing into the room.
                var exitPos = new Vector3(width * s * 0.5f, 0f, 0.8f);
                int d = (south ?? "").ToUpperInvariant().IndexOf('D');
                if (d >= 0) exitPos = new Vector3(d * s + s * 0.5f, 0f, 0.8f);
                var exit = new GameObject("Eingang");
                exit.transform.SetParent(root.transform, false);
                exit.transform.localPosition = exitPos;
                exit.AddComponent<InteriorExit>();
            }
            return root;
        }

        static void Side(ModularKit kit, Transform root, string pattern, int count, System.Func<int, Vector3> pos, float yaw, string label)
        {
            pattern = (pattern ?? "").ToUpperInvariant();
            for (int i = 0; i < count; i++)
            {
                char ch = i < pattern.Length ? pattern[i] : 'W';
                GameObject prefab = ch == 'D' ? kit.WallDoor : ch == 'F' ? kit.WallWindow : ch == '-' ? null : kit.Wall;
                if (prefab == null && ch != '-') prefab = kit.Wall;
                Place(prefab, root, pos(i), yaw + kit.WallYawOffset, label + "_" + (i + 1) + "_" + ch);
            }
        }

        static void Place(GameObject prefab, Transform parent, Vector3 localPos, float yaw, string name)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
