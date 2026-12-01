using UnityEngine;

namespace PMW.World
{
    /// <summary>Shows/hides the renderers of this object depending on state "sichtbar" (ja/nein). Recorded like every state.</summary>
    [RequireComponent(typeof(ObjectState))]
    public sealed class StateVisibility : MonoBehaviour
    {
        public const string Key = "sichtbar";
        ObjectState _state;

        void Awake() => _state = GetComponent<ObjectState>();
        void OnEnable() { _state.Changed += OnChanged; Apply(); }
        void OnDisable() => _state.Changed -= OnChanged;
        void OnChanged(string key, string value, bool instant) { if (key == Key) Apply(); }

        void Apply()
        {
            bool visible = !_state.Is(Key, "nein");
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }
    }
}
