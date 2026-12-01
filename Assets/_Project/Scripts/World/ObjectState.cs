using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    [Serializable]
    public sealed class StateEntry
    {
        public string Key;
        public string Value;
    }

    /// <summary>
    /// Named states of an object (Tür: offen/geschlossen/abgeschlossen, Kühlschrank: Inhalt, Zettel: Text …).
    /// Live changes are published (and recorded into takes); playback sets states silently. Visual components
    /// (StateVisual, StateText, StateAttach) react to changes, so film playback reproduces them exactly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ObjectState : MonoBehaviour
    {
        static readonly List<ObjectState> s_All = new List<ObjectState>();
        public static IReadOnlyList<ObjectState> All => s_All;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();

        [Tooltip("Stabile Kennung (leer = automatisch aus dem Hierarchy-Pfad). Wird in Aufnahmen und Spielständen benutzt.")]
        public string Id;
        [Tooltip("Startzustände, z. B. tuer = geschlossen, inhalt = Apfel;Wasser;Sandwich")]
        public List<StateEntry> Initial = new List<StateEntry>();

        readonly Dictionary<string, string> _values = new Dictionary<string, string>();
        bool _init;

        /// <summary>Raised for every change (live or playback). Args: key, value, instant.</summary>
        public event Action<string, string, bool> Changed;

        void Awake() => Init();

        void OnEnable() { Init(); if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() => s_All.Remove(this);

        void Init()
        {
            if (_init) return;
            _init = true;
            if (string.IsNullOrEmpty(Id)) Id = "obj:" + PathOf(transform);
            foreach (var e in Initial) if (e != null && !string.IsNullOrEmpty(e.Key)) _values[e.Key] = e.Value ?? "";
        }

        public static string PathOf(Transform t)
        {
            var parts = new List<string>();
            while (t != null)
            {
                int dup = 0;
                if (t.parent != null)
                    for (int i = 0; i < t.GetSiblingIndex(); i++) if (t.parent.GetChild(i).name == t.name) dup++;
                parts.Insert(0, dup > 0 ? t.name + "#" + dup : t.name);
                t = t.parent;
            }
            return string.Join("/", parts);
        }

        public static ObjectState Find(string id)
        {
            foreach (var s in s_All) if (s != null && s.Id == id) return s;
            return null;
        }

        /// <summary>Returns the ObjectState on <paramref name="go"/>, adding one if missing.</summary>
        public static ObjectState On(GameObject go)
        {
            var s = go.GetComponent<ObjectState>();
            if (s == null) s = go.AddComponent<ObjectState>();
            s.Init();
            return s;
        }

        public string Get(string key, string fallback = "")
        {
            Init();
            return key != null && _values.TryGetValue(key, out var v) ? v : fallback;
        }

        public bool Is(string key, string value) => string.Equals(Get(key), value ?? "", StringComparison.OrdinalIgnoreCase);

        public IEnumerable<KeyValuePair<string, string>> Values { get { Init(); return _values; } }

        /// <summary>Live change (gameplay): published on the EventBus and therefore recorded.</summary>
        public void Set(string key, string value) => SetInternal(key, value, publish: true, instant: false);

        /// <summary>Change without publishing (film playback, loading a save).</summary>
        public void SetSilently(string key, string value, bool instant = true) => SetInternal(key, value, publish: false, instant: instant);

        void SetInternal(string key, string value, bool publish, bool instant)
        {
            Init();
            if (string.IsNullOrEmpty(key)) return;
            value = value ?? "";
            if (_values.TryGetValue(key, out var old) && old == value) return;
            _values[key] = value;
            Changed?.Invoke(key, value, instant);
            if (publish) EventBus.Publish(new ObjectStateChangedEvent { ObjectId = Id, Key = key, Value = value });
        }

        // ---- list values ("Apfel;Wasser;Sandwich") --------------------------------------------

        public List<string> GetList(string key)
        {
            var l = new List<string>();
            foreach (var p in Get(key).Split(';')) if (!string.IsNullOrWhiteSpace(p)) l.Add(p.Trim());
            return l;
        }

        public void AddToList(string key, string item)
        {
            var l = GetList(key);
            l.Add(item);
            Set(key, string.Join(";", l));
        }

        public bool RemoveFromList(string key, string item)
        {
            var l = GetList(key);
            int i = l.FindIndex(x => string.Equals(x, item, StringComparison.OrdinalIgnoreCase));
            if (i < 0) return false;
            l.RemoveAt(i);
            Set(key, string.Join(";", l));
            return true;
        }

        public List<StateEntry> Snapshot()
        {
            Init();
            var l = new List<StateEntry>();
            foreach (var kv in _values) l.Add(new StateEntry { Key = kv.Key, Value = kv.Value });
            return l;
        }
    }
}
