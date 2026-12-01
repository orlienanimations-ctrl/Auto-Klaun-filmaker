using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// Clothing/accessories of a character: attachments from the CharacterDefinition placed on humanoid bones.
    /// Toggled in the in-game character editor; the enabled set is saved with the production.
    /// </summary>
    public sealed class CharacterAppearance : MonoBehaviour
    {
        public CharacterDefinition Definition;
        readonly Dictionary<string, GameObject> _spawned = new Dictionary<string, GameObject>();
        readonly HashSet<string> _enabled = new HashSet<string>();
        bool _initialized;

        void Start()
        {
            if (!_initialized) ResetToDefaults();
        }

        public IEnumerable<string> Enabled => _enabled;
        public bool IsOn(string name) => _enabled.Contains(name);

        public void ResetToDefaults()
        {
            _initialized = true;
            Clear();
            if (Definition == null) return;
            foreach (var a in Definition.Attachments) if (a != null && a.DefaultOn) _enabled.Add(a.Name);
            Rebuild();
        }

        public void SetEnabled(IEnumerable<string> names)
        {
            _initialized = true;
            Clear();
            if (names != null) foreach (var n in names) _enabled.Add(n);
            Rebuild();
        }

        public void Toggle(string name, bool on)
        {
            if (on) _enabled.Add(name); else _enabled.Remove(name);
            Rebuild();
        }

        void Clear()
        {
            foreach (var go in _spawned.Values) if (go != null) Destroy(go);
            _spawned.Clear();
            _enabled.Clear();
        }

        void Rebuild()
        {
            foreach (var go in _spawned.Values) if (go != null) Destroy(go);
            _spawned.Clear();
            if (Definition == null) return;
            var actor = GetComponent<Actor>();
            var anim = actor != null ? actor.Animator : null;
            foreach (var a in Definition.Attachments)
            {
                if (a == null || a.Prefab == null || !_enabled.Contains(a.Name)) continue;
                Transform bone = anim != null && anim.isHuman ? anim.GetBoneTransform(a.Bone) : null;
                if (bone == null) bone = actor != null && actor.Model != null ? actor.Model : transform;
                var go = Instantiate(a.Prefab, bone);
                go.name = "Zubehör_" + a.Name;
                go.transform.localPosition = a.Position;
                go.transform.localRotation = Quaternion.Euler(a.Euler);
                go.transform.localScale = a.Scale;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                _spawned[a.Name] = go;
            }
        }
    }
}
