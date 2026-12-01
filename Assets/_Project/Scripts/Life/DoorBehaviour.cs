using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Opens/closes a door by rotating it around its pivot (the pivot must sit on the hinge).
    /// Add next to a SmartObject that offers the "door" activity.
    /// </summary>
    public sealed class DoorBehaviour : MonoBehaviour, IInteractionBehaviour
    {
        [Tooltip("Objekt, das gedreht wird (leer = dieses Objekt).")]
        public Transform Door;
        public float OpenAngle = 95f;
        public float Speed = 180f;
        public bool IsOpen;

        float _closedY;
        bool _init;

        void Awake() => Init();

        void Init()
        {
            if (_init) return;
            _init = true;
            if (Door == null) Door = transform;
            _closedY = Door.localEulerAngles.y;
        }

        public void OnActivityBegin(Actor actor, ActivityDefinition activity) { Init(); IsOpen = !IsOpen; }
        public void OnActivityEnd(Actor actor, ActivityDefinition activity) { }

        void Update()
        {
            if (!_init) return;
            float target = _closedY + (IsOpen ? OpenAngle : 0f);
            var e = Door.localEulerAngles;
            e.y = Mathf.MoveTowardsAngle(e.y, target, Speed * Time.deltaTime);
            Door.localEulerAngles = e;
        }
    }
}
