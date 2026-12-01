using System.Collections.Generic;
using System.IO;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Recording
{
    /// <summary>Takes of the current production: cached in memory, persisted as &lt;folder&gt;/&lt;id&gt;.take.</summary>
    public sealed class TakeLibrary
    {
        readonly Dictionary<string, Take> _cache = new Dictionary<string, Take>();
        public string Folder { get; private set; }

        public void SetFolder(string folder)
        {
            Folder = folder;
            _cache.Clear();
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
        }

        string PathOf(string id) => Path.Combine(Folder, id + ".take");

        public void Add(Take take)
        {
            if (take == null) return;
            _cache[take.Id] = take;
            Save(take);
        }

        public void Save(Take take)
        {
            if (string.IsNullOrEmpty(Folder)) { PMWLog.Warn("TakeLibrary: no folder set – take only kept in memory."); return; }
            FileIO.WriteStreamAtomic(PathOf(take.Id), s => TakeSerializer.Write(s, take));
        }

        public Take Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_cache.TryGetValue(id, out var t)) return t;
            if (string.IsNullOrEmpty(Folder)) return null;
            var p = PathOf(id);
            if (!File.Exists(p)) { PMWLog.Warn($"Take file missing: {p}"); return null; }
            try
            {
                using (var fs = File.OpenRead(p)) t = TakeSerializer.Read(fs);
                _cache[id] = t;
                return t;
            }
            catch (System.Exception e)
            {
                PMWLog.Error($"Could not read take {id}: {e.Message}");
                return null;
            }
        }

        public void Delete(string id)
        {
            _cache.Remove(id);
            if (string.IsNullOrEmpty(Folder)) return;
            var p = PathOf(id);
            if (File.Exists(p)) File.Delete(p);
        }

        public List<string> ListIds()
        {
            var ids = new List<string>(_cache.Keys);
            if (!string.IsNullOrEmpty(Folder) && Directory.Exists(Folder))
                foreach (var f in Directory.GetFiles(Folder, "*.take"))
                {
                    var id = Path.GetFileNameWithoutExtension(f);
                    if (!ids.Contains(id)) ids.Add(id);
                }
            return ids;
        }

        /// <summary>Spawns actors referenced by the take that do not exist in the scene yet.</summary>
        public static void EnsureActorsExist(Take take)
        {
            if (take == null) return;
            foreach (var tr in take.Tracks)
            {
                if (ActorRegistry.Get(tr.ActorId) != null || tr.Frames.Count == 0) continue;
                var f = tr.Frames[0];
                var a = ActorFactory.SpawnFromCatalog(tr.Kind, tr.DefinitionId, tr.ActorId, f.Position, f.Rotation);
                if (a != null)
                {
                    a.Id = tr.ActorId; // keep the recorded id exactly
                    a.SetDriver(PlaybackDriver.Instance);
                }
            }
        }
    }
}
