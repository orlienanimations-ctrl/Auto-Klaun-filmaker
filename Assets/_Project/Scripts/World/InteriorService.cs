using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// Loads interiors on demand at a reserved place far outside the map (so the map is never modified), builds
    /// their NavMesh at runtime and moves characters in and out. Interiors stay loaded for the session, so recorded
    /// scenes inside them play back correctly.
    /// </summary>
    public sealed class InteriorService
    {
        public static readonly Vector3 Origin = new Vector3(15000f, 0f, 15000f);
        const float Spacing = 400f;

        readonly Dictionary<string, GameObject> _loaded = new Dictionary<string, GameObject>();
        readonly Dictionary<string, (Pose pose, string interiorId)> _returnPoints = new Dictionary<string, (Pose, string)>();
        readonly List<InteriorDefinition> _known = new List<InteriorDefinition>();
        Transform _root;

        public IEnumerable<string> LoadedIds => _loaded.Keys;
        public IReadOnlyList<InteriorDefinition> Known => _known;

        public InteriorService(IEnumerable<InteriorDefinition> known)
        {
            if (known != null) foreach (var d in known) if (d != null && !_known.Contains(d)) _known.Add(d);
        }

        public InteriorDefinition Find(string id)
        {
            foreach (var d in _known) if (d != null && d.Id == id) return d;
            return null;
        }

        public void Register(InteriorDefinition def) { if (def != null && !_known.Contains(def)) _known.Add(def); }

        public GameObject Load(InteriorDefinition def)
        {
            if (def == null || def.Prefab == null) { PMWLog.Warn("Innenraum ohne Prefab."); return null; }
            Register(def);
            if (_loaded.TryGetValue(def.Id, out var existing) && existing != null) return existing;
            if (_root == null) _root = new GameObject("[PMW_Interiors]").transform;
            var pos = Origin + new Vector3(_loaded.Count * Spacing, 0f, 0f);
            var go = Object.Instantiate(def.Prefab, pos, Quaternion.identity, _root);
            go.name = "Interior_" + def.Label;
            PropService.EnsureCollider(go);
            Physics.SyncTransforms();
            if (def.BuildNavMesh && go.GetComponentInChildren<NavArea>() == null)
            {
                var area = new GameObject("NavArea").AddComponent<NavArea>();
                area.transform.SetParent(go.transform, false);
                var b = Bounds(go);
                area.transform.position = b.center;
                area.Size = b.size + new Vector3(2f, 4f, 2f);
                area.Data = area.Build();
                area.AddData();
            }
            _loaded[def.Id] = go;
            return go;
        }

        public void LoadAll(IEnumerable<string> ids)
        {
            if (ids == null) return;
            foreach (var id in ids) { var d = Find(id); if (d != null) Load(d); }
        }

        public Pose EntryPose(InteriorDefinition def)
        {
            var go = Load(def);
            if (go == null) return new Pose(Origin, Quaternion.identity);
            var exit = go.GetComponentInChildren<InteriorExit>();
            if (exit != null) return new Pose(exit.transform.position + exit.transform.forward * 1.2f, Quaternion.LookRotation(exit.transform.forward));
            if (!string.IsNullOrEmpty(def.EntryPointName))
                foreach (var t in go.GetComponentsInChildren<Transform>())
                    if (t.name == def.EntryPointName) return new Pose(t.position, t.rotation);
            var b = Bounds(go);
            return new Pose(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Quaternion.identity);
        }

        /// <summary>Remembers where the actor came from and returns the pose inside.</summary>
        public Pose Enter(string actorId, BuildingEntrance entrance)
        {
            _returnPoints[actorId] = (entrance.ReturnPose, entrance.Interior != null ? entrance.Interior.Id : "");
            var pose = EntryPose(entrance.Interior);
            EventBus.Publish(new InteriorChangedEvent { ActorId = actorId, InteriorId = entrance.Interior != null ? entrance.Interior.Id : "", Entered = true });
            return pose;
        }

        /// <summary>Pose outside for an actor leaving an interior (falls back to the world spawn).</summary>
        public Pose Exit(string actorId, Pose fallback)
        {
            var pose = _returnPoints.TryGetValue(actorId, out var r) ? r.pose : fallback;
            string interior = _returnPoints.TryGetValue(actorId, out var r2) ? r2.interiorId : "";
            _returnPoints.Remove(actorId);
            EventBus.Publish(new InteriorChangedEvent { ActorId = actorId, InteriorId = interior, Entered = false });
            return pose;
        }

        public bool IsInside(Vector3 p) => (p - Origin).x > -Spacing && Mathf.Abs(p.z - Origin.z) < Spacing;

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, new Vector3(10f, 4f, 10f));
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
