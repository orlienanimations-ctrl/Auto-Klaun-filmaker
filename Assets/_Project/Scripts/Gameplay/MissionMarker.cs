using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    /// <summary>Place in the map as a mission target. Menu: PMW > World > Add Mission Marker at Scene View.</summary>
    public sealed class MissionMarker : MonoBehaviour
    {
        public string Id = "marker";
        public float Radius = 4f;
        public bool ShowBeacon = true;
        GameObject _beacon;
        bool _inside;

        public bool Highlighted { get; private set; }

        public void SetHighlighted(bool on)
        {
            Highlighted = on;
            if (on && ShowBeacon && _beacon == null)
            {
                _beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(_beacon.GetComponent<Collider>());
                _beacon.name = "Beacon";
                _beacon.transform.SetParent(transform, false);
                _beacon.transform.localPosition = Vector3.up * 15f;
                _beacon.transform.localScale = new Vector3(Radius * 0.3f, 15f, Radius * 0.3f);
                var r = _beacon.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.sharedMaterial = new Material(r.sharedMaterial) { color = new Color(1f, 0.8f, 0.1f) };
            }
            if (_beacon != null) _beacon.SetActive(on);
        }

        void Update()
        {
            if (!Services.TryGet<PlayerController>(out var pc) || !pc.Active || pc.Controlled == null) { _inside = false; return; }
            bool inside = Vector3.Distance(pc.Controlled.transform.position, transform.position) <= Radius;
            if (inside && !_inside) EventBus.Publish(new MarkerReachedEvent { MarkerId = Id, ActorId = pc.Character.Id });
            _inside = inside;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }
}
