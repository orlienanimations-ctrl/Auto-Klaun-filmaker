using UnityEngine;

namespace PMW.World
{
    /// <summary>Displays a state value as 3D text (e.g. the text written on a note). No code needed.</summary>
    [RequireComponent(typeof(ObjectState))]
    public sealed class StateText : MonoBehaviour
    {
        public string Key = "text";
        [Tooltip("Leer = wird automatisch als Kind angelegt.")]
        public TextMesh Text;
        public Vector3 LocalPosition = new Vector3(0f, 0.01f, 0f);
        public Vector3 LocalEuler = new Vector3(90f, 0f, 0f);
        public float CharacterSize = 0.012f;
        public int FontSize = 48;
        public Color Color = new Color(0.1f, 0.1f, 0.3f);
        [Tooltip("Zeilenumbruch nach so vielen Zeichen.")] public int WrapAt = 28;

        ObjectState _state;

        void Awake()
        {
            _state = GetComponent<ObjectState>();
            if (Text == null)
            {
                var go = new GameObject("Text");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = LocalPosition;
                go.transform.localRotation = Quaternion.Euler(LocalEuler);
                Text = go.AddComponent<TextMesh>();
                Text.anchor = TextAnchor.MiddleCenter;
                Text.alignment = TextAlignment.Center;
            }
            Text.characterSize = CharacterSize;
            Text.fontSize = FontSize;
            Text.color = Color;
        }

        void OnEnable() { _state.Changed += OnChanged; Show(_state.Get(Key)); }
        void OnDisable() => _state.Changed -= OnChanged;

        void OnChanged(string key, string value, bool instant) { if (key == Key) Show(value); }

        void Show(string value)
        {
            if (Text == null) return;
            value = value ?? "";
            if (WrapAt > 4)
            {
                var sb = new System.Text.StringBuilder();
                int col = 0;
                foreach (var word in value.Split(' '))
                {
                    if (col > 0 && col + word.Length > WrapAt) { sb.Append('\n'); col = 0; }
                    else if (col > 0) { sb.Append(' '); col++; }
                    sb.Append(word);
                    col += word.Length;
                }
                value = sb.ToString();
            }
            Text.text = value;
        }
    }
}
