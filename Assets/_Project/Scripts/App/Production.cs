using System;
using System.Collections.Generic;
using System.IO;
using PMW.Actors;
using PMW.Core;
using PMW.Film;
using PMW.Gameplay;
using PMW.World;
using UnityEngine;

namespace PMW.App
{
    [Serializable]
    public sealed class CastEntry
    {
        public string ActorId;
        public string DefinitionId;
        public ActorKind Kind;
        public string DisplayName;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public string VehicleActorId; // character sitting in this vehicle
        public List<string> Attachments = new List<string>(); // enabled clothing/accessories
    }

    [Serializable]
    public sealed class ObjectStateEntry
    {
        public string Id;
        public List<StateEntry> Values = new List<StateEntry>();
    }

    [Serializable]
    public sealed class LifeStateEntry
    {
        public string ActorId;
        public List<string> NeedIds = new List<string>();
        public List<float> Values = new List<float>();
    }

    /// <summary>
    /// One production = one film + the game state it was made in. Game and film share this single file:
    /// production.json (+ takes/*.take) in persistentDataPath/Productions/&lt;name&gt;/.
    /// </summary>
    [Serializable]
    public sealed class ProductionData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string Name;
        public string WorldId;
        public string SceneName;
        public string CreatedUtc;
        public string ModifiedUtc;

        public string PlayerActorId;
        public List<CastEntry> Cast = new List<CastEntry>();
        public WorldStateData World = new WorldStateData();
        public List<FilmCameraData> Cameras = new List<FilmCameraData>();
        public SequenceData Sequence = new SequenceData();
        public GameProgressData Progress = new GameProgressData();
        public List<LifeStateEntry> LifeStates = new List<LifeStateEntry>();
        public List<ObjectStateEntry> ObjectStates = new List<ObjectStateEntry>();
        public List<string> LoadedInteriors = new List<string>();
        public float SequenceCursor;
    }

    public struct ProductionInfo
    {
        public string Name;
        public string Folder;
        public string SceneName;
        public string ModifiedUtc;
        public float Duration;
    }

    public static class ProductionStore
    {
        public const string FileName = "production.json";

        public static string FolderFor(string name) => Path.Combine(FileIO.ProductionsRoot, PMWId.Sanitize(name));
        public static string TakesFolder(string folder) => Path.Combine(folder, "takes");

        public static string UniqueName(string wanted)
        {
            string baseName = string.IsNullOrWhiteSpace(wanted) ? "Mein Film" : wanted.Trim();
            string name = baseName;
            for (int i = 2; Directory.Exists(FolderFor(name)); i++) name = baseName + " " + i;
            return name;
        }

        public static void Save(ProductionData data)
        {
            data.ModifiedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var folder = FolderFor(data.Name);
            FileIO.WriteAllTextAtomic(Path.Combine(folder, FileName), JsonUtility.ToJson(data, true));
        }

        public static ProductionData Load(string name)
        {
            var path = Path.Combine(FolderFor(name), FileName);
            if (!File.Exists(path)) return null;
            var data = JsonUtility.FromJson<ProductionData>(File.ReadAllText(path));
            if (data == null) return null;
            if (data.Version > ProductionData.CurrentVersion)
                PMWLog.Warn($"Production '{name}' was saved with a newer version ({data.Version}).");
            data.Cast = data.Cast ?? new List<CastEntry>();
            data.World = data.World ?? new WorldStateData();
            data.Cameras = data.Cameras ?? new List<FilmCameraData>();
            data.Sequence = data.Sequence ?? new SequenceData();
            data.Progress = data.Progress ?? new GameProgressData();
            data.LifeStates = data.LifeStates ?? new List<LifeStateEntry>();
            data.ObjectStates = data.ObjectStates ?? new List<ObjectStateEntry>();
            data.LoadedInteriors = data.LoadedInteriors ?? new List<string>();
            return data;
        }

        public static List<ProductionInfo> List()
        {
            var list = new List<ProductionInfo>();
            foreach (var dir in Directory.GetDirectories(FileIO.ProductionsRoot))
            {
                var path = Path.Combine(dir, FileName);
                if (!File.Exists(path)) continue;
                try
                {
                    var d = JsonUtility.FromJson<ProductionData>(File.ReadAllText(path));
                    list.Add(new ProductionInfo
                    {
                        Name = d.Name,
                        Folder = dir,
                        SceneName = d.SceneName,
                        ModifiedUtc = d.ModifiedUtc,
                        Duration = d.Sequence != null ? d.Sequence.Duration : 0f
                    });
                }
                catch (Exception e) { PMWLog.Warn($"Unreadable production {dir}: {e.Message}"); }
            }
            list.Sort((a, b) => string.CompareOrdinal(b.ModifiedUtc ?? "", a.ModifiedUtc ?? ""));
            return list;
        }

        public static void Delete(string name)
        {
            var folder = FolderFor(name);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
