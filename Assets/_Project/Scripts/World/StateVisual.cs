using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.World
{
    public enum StateVisualMode { Rotation = 0, Position = 1, Active = 2, Scale = 3 }

    [Serializable]
    public sealed class StateVisualRule
    {
        [Tooltip("Zustand, z. B. tuer")] public string Key = "tuer";
        [Tooltip("Wert, bei dem diese Darstellung gilt, z. B. offen")] public string Value = "offen";
        [Tooltip("Bewegtes Objekt (leer = dieses Objekt).")] public Transform Target;
        public StateVisualMode Mode = StateVisualMode.Rotation;
        [Tooltip("Lokale Drehung/Position/Skalierung bei diesem Wert.")] public Vector3 Vector = new Vector3(0f, 95f, 0f);
        [Tooltip("Nur für Modus Active: sichtbar ja/nein.")] public bool Active = true;
    }

    /// <summary>
    /// Shows an object state visually without code: e.g. "tuer = offen" → hinge rotated 95°. When no rule matches the
    /// current value, the target returns to its original pose. Smooth in play, instant during film scrubbing.
    /// </summary>
    [RequireComponent(typeof(ObjectState))]
    public sealed class StateVisual : MonoBehaviour
    {
        public List<StateVisualRule> Rules = new List<StateVisualRule>();
        [Tooltip("Grad bzw. Meter pro Sekunde.")] public float Speed = 240f;

        ObjectState _state;
        struct Pose3 { public Vector3 Pos; public Quaternion Rot; public Vector3 Scale; public bool Active; }
        readonly Dictionary<Transform, Pose3> _rest = new Dictionary<Transform, Pose3>();
        readonly Dictionary<Transform, Pose3> _goal = new Dictionary<Transform, Pose3>();

        void Awake()
        {
            _state = GetComponent<ObjectState>();
            foreach (var r in Rules)
            {
                var t = r.Target != null ? r.Target : transform;
                if (!_rest.ContainsKey(t))
                    _rest[t] = new Pose3 { Pos = t.localPosition, Rot = t.localRotation, Scale = t.localScale, Active = t.gameObject.activeSelf };
            }
        }

        void OnEnable() { if (_state != null) { _state.Changed += OnChanged; Refresh(true); } }
        void OnDisable() { if (_state != null) _state.Changed -= OnChanged; }

        void OnChanged(string key, string value, bool instant) => Refresh(instant);

        /// <summary>Recomputes the goal pose of every target from the current states.</summary>
        public void Refresh(bool instant)
        {
            _goal.Clear();
            foreach (var kv in _rest) _goal[kv.Key] = kv.Value;
            foreach (var r in Rules)
            {
                var t = r.Target != null ? r.Target : transform;
                if (!_goal.TryGetValue(t, out var g) || !_state.Is(r.Key, r.Value)) continue;
                switch (r.Mode)
                {
                    case StateVisualMode.Rotation: g.Rot = Quaternion.Euler(r.Vector); break;
                    case StateVisualMode.Position: g.Pos = r.Vector; break;
                    case StateVisualMode.Scale: g.Scale = r.Vector; break;
                    case StateVisualMode.Active: g.Active = r.Active; break;
                }
                _goal[t] = g;
            }
            foreach (var kv in _goal)
            {
                if (kv.Key == null) continue;
                if (kv.Key != transform && kv.Key.gameObject.activeSelf != kv.Value.Active) kv.Key.gameObject.SetActive(kv.Value.Active);
                if (instant) Step(kv.Key, kv.Value, float.MaxValue);
            }
        }

        void Update()
        {
            float d = Speed * Time.deltaTime;
            foreach (var kv in _goal) Step(kv.Key, kv.Value, d);
        }

        static void Step(Transform t, Pose3 g, float maxDelta)
        {
            if (t == null) return;
            t.localRotation = Quaternion.RotateTowards(t.localRotation, g.Rot, maxDelta);
            t.localPosition = Vector3.MoveTowards(t.localPosition, g.Pos, maxDelta / 100f);
            t.localScale = Vector3.MoveTowards(t.localScale, g.Scale, maxDelta / 100f);
        }
    }
}
