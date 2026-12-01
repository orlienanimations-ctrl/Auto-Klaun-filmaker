using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>
    /// Finds Synty POLYGON content in the project without manual folder selection. Works with the classic layout
    /// (Assets/PolygonCity/Prefabs/Characters) and the newer one (Assets/Synty/PolygonCity/Prefabs/...),
    /// across any number of installed packs. Only paths containing "polygon" or "synty" are considered, so
    /// the prefabs of your map are not picked up.
    /// </summary>
    public static class SyntyScanner
    {
        public sealed class Result
        {
            public readonly List<string> Characters = new List<string>();
            public readonly List<string> Vehicles = new List<string>();
            public readonly List<string> Props = new List<string>();
            public readonly List<string> Animals = new List<string>();
            public readonly List<string> AnimationFolders = new List<string>();
            public readonly SortedSet<string> Packs = new SortedSet<string>();

            public string Summary =>
                $"{Packs.Count} Synty-Pakete · {Characters.Count} Charakter- · {Vehicles.Count} Fahrzeug- · {Animals.Count} Tier- · {Props.Count} Requisiten-Prefabs";
        }

        static readonly string[] CharacterFolders = { "/characters/", "/character/", "/chars/" };
        static readonly string[] VehicleFolders = { "/vehicles/", "/vehicle/" };
        static readonly string[] PropFolders = { "/props/", "/prop/" };

        public static Result Scan()
        {
            var r = new Result();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(PMWPaths.Root + "/", StringComparison.Ordinal)) continue;
                string lower = path.ToLowerInvariant();
                if (!(lower.Contains("polygon") || lower.Contains("synty"))) continue;
                if (lower.Contains("/demo") || lower.Contains("/sample") || lower.Contains("/_scenes")) continue;

                r.Packs.Add(PackName(path));
                string file = System.IO.Path.GetFileName(lower);
                if (lower.Contains("/animals/") || lower.Contains("/animal/") || file.StartsWith("sm_chr_animal") || file.Contains("_animal_")) r.Animals.Add(path);
                else if (ContainsAny(lower, CharacterFolders) || file.StartsWith("sm_chr_") || file.StartsWith("character_")) r.Characters.Add(path);
                else if (ContainsAny(lower, VehicleFolders) || file.StartsWith("sm_veh_")) r.Vehicles.Add(path);
                else if (ContainsAny(lower, PropFolders) || file.StartsWith("sm_prop_")) r.Props.Add(path);
            }
            return r;
        }

        static bool ContainsAny(string s, string[] parts)
        {
            foreach (var p in parts) if (s.Contains(p)) return true;
            return false;
        }

        static string PackName(string path)
        {
            var parts = path.Split('/');
            foreach (var p in parts)
                if (p.StartsWith("Polygon", StringComparison.OrdinalIgnoreCase)) return p;
            return parts.Length > 1 ? parts[1] : path;
        }
    }
}
