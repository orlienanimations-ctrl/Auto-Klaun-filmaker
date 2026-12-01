using PMW.World;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// Lets a character hold this object (Stift, Tasse, Lebensmittel …): when state <see cref="Key"/> contains an
    /// actor id, the object moves to that actor's hand; empty value → back to its original place. Driven by states,
    /// so it also works in film playback.
    /// </summary>
    [RequireComponent(typeof(ObjectState))]
    public sealed class StateAttach : MonoBehaviour
    {
        public const string DefaultKey = "gehalten_von";
        public string Key = DefaultKey;
        public HumanBodyBones Bone = HumanBodyBones.RightHand;
        public Vector3 HandPosition = new Vector3(0f, 0.05f, 0.03f);
        public Vector3 HandEuler = Vector3.zero;

        ObjectState _state;
        Transform _originalParent;
        Vector3 _originalPos;
        Quaternion _originalRot;
        Vector3 _originalScale;

        void Awake()
        {
            _state = GetComponent<ObjectState>();
            _originalParent = transform.parent;
            _originalPos = transform.localPosition;
            _originalRot = transform.localRotation;
            _originalScale = transform.localScale;
        }

        void OnEnable() { _state.Changed += OnChanged; Apply(_state.Get(Key)); }
        void OnDisable() => _state.Changed -= OnChanged;

        void OnChanged(string key, string value, bool instant) { if (key == Key) Apply(value); }

        void Apply(string actorId)
        {
            var actor = string.IsNullOrEmpty(actorId) ? null : ActorRegistry.Get(actorId);
            if (actor == null)
            {
                transform.SetParent(_originalParent, false);
                transform.localPosition = _originalPos;
                transform.localRotation = _originalRot;
                transform.localScale = _originalScale;
                return;
            }
            var anim = actor.Animator;
            Transform bone = anim != null && anim.isHuman ? anim.GetBoneTransform(Bone) : null;
            if (bone == null) bone = actor.Model != null ? actor.Model : actor.transform;
            transform.SetParent(bone, true);
            transform.localPosition = HandPosition;
            transform.localRotation = Quaternion.Euler(HandEuler);
        }
    }
}
