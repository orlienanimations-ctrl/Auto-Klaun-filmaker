using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    /// <summary>A placeable set piece (one Synty prefab). Create in bulk: PMW > Content > Create Prop Definitions from Selection.</summary>
    [CreateAssetMenu(menuName = "PMW/Prop Definition", fileName = "PropDefinition_New")]
    public sealed class PropDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string Category = "Allgemein";
        public GameObject Prefab;
        [Tooltip("Optional unlock id granted by a mission. Empty = always available.")]
        public string RequiredUnlock;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }

    [CreateAssetMenu(menuName = "PMW/Prop Catalog", fileName = "PropCatalog")]
    public sealed class PropCatalog : ScriptableObject
    {
        public List<PropDefinition> Props = new List<PropDefinition>();

        public PropDefinition Find(string id)
        {
            for (int i = 0; i < Props.Count; i++)
                if (Props[i] != null && Props[i].Id == id) return Props[i];
            return null;
        }
    }

    [Serializable]
    public struct PlacedPropData
    {
        public string InstanceId;
        public string DefinitionId;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    /// <summary>Marks a prop instance placed by the Director (so it is saved with the production).</summary>
    public sealed class PlacedProp : MonoBehaviour
    {
        public string InstanceId;
        public string DefinitionId;
    }

    /// <summary>Spawns, removes, saves and restores placed props.</summary>
    public sealed class PropService
    {
        readonly PropCatalog _catalog;
        readonly List<PlacedProp> _props = new List<PlacedProp>();
        Transform _root;

        public PropService(PropCatalog catalog) { _catalog = catalog; }

        public PropCatalog Catalog => _catalog;
        public IReadOnlyList<PlacedProp> Props { get { _props.RemoveAll(p => p == null); return _props; } }

        Transform Root
        {
            get
            {
                if (_root == null) _root = new GameObject("[PMW_Props]").transform;
                return _root;
            }
        }

        public PlacedProp Spawn(PropDefinition def, Vector3 pos, Quaternion rot, Vector3? scale = null, string instanceId = null)
        {
            if (def == null || def.Prefab == null) { PMWLog.Warn("Prop definition without prefab."); return null; }
            var go = UnityEngine.Object.Instantiate(def.Prefab, pos, rot, Root);
            go.name = def.Label;
            if (scale.HasValue && scale.Value != Vector3.zero) go.transform.localScale = scale.Value;
            EnsureCollider(go);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
            var pp = go.AddComponent<PlacedProp>();
            pp.InstanceId = string.IsNullOrEmpty(instanceId) ? PMWId.New("prop") : instanceId;
            pp.DefinitionId = def.Id;
            _props.Add(pp);
            return pp;
        }

        public void Remove(PlacedProp p)
        {
            if (p == null) return;
            _props.Remove(p);
            UnityEngine.Object.Destroy(p.gameObject);
        }

        public void Clear()
        {
            foreach (var p in _props) if (p != null) UnityEngine.Object.Destroy(p.gameObject);
            _props.Clear();
        }

        public List<PlacedPropData> Capture()
        {
            var list = new List<PlacedPropData>();
            foreach (var p in Props)
            {
                list.Add(new PlacedPropData
                {
                    InstanceId = p.InstanceId,
                    DefinitionId = p.DefinitionId,
                    Position = p.transform.position,
                    Rotation = p.transform.rotation,
                    Scale = p.transform.localScale
                });
            }
            return list;
        }

        public void Restore(List<PlacedPropData> data)
        {
            Clear();
            if (data == null || _catalog == null) return;
            foreach (var d in data)
            {
                var def = _catalog.Find(d.DefinitionId);
                if (def == null) { PMWLog.Warn($"Prop '{d.DefinitionId}' not in catalog – skipped."); continue; }
                Spawn(def, d.Position, d.Rotation, d.Scale, d.InstanceId);
            }
        }

        /// <summary>Guarantees a collider so the prop can be clicked and stands on the ground.</summary>
        public static void EnsureCollider(GameObject go)
        {
            if (go.GetComponentInChildren<Collider>() != null) return;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            var box = go.AddComponent<BoxCollider>();
            var t = go.transform;
            box.center = t.InverseTransformPoint(b.center);
            var ls = t.lossyScale;
            box.size = new Vector3(b.size.x / Mathf.Max(0.0001f, Mathf.Abs(ls.x)),
                                   b.size.y / Mathf.Max(0.0001f, Mathf.Abs(ls.y)),
                                   b.size.z / Mathf.Max(0.0001f, Mathf.Abs(ls.z)));
        }
    }

    [Serializable]
    public sealed class WorldStateData
    {
        public EnvironmentState Environment = new EnvironmentState { Hour = 14f, WeatherIndex = -1 };
        public List<PlacedPropData> Props = new List<PlacedPropData>();
    }
}
