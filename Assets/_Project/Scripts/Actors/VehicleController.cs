using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// Arcade car physics on a single Rigidbody (no WheelColliders needed – works with any Synty car mesh).
    /// Drivers set Throttle/Steer/Brake. Characters enter via <see cref="Enter"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        /// <summary>ObjectState key: "ja" = verriegelt.</summary>
        public const string LockedKey = "verriegelt";

        public VehicleDefinition Definition;

        [HideInInspector] public float Throttle;   // -1..1
        [HideInInspector] public float Steer;      // -1..1
        [HideInInspector] public bool Brake;

        public Rigidbody Body { get; private set; }
        public Actor Occupant { get; private set; }
        public bool Grounded { get; private set; }
        public float ForwardSpeed { get; private set; }

        readonly List<Transform> _wheels = new List<Transform>();
        float _upsideDownTimer;
        bool _simulated = true;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = new Vector3(0f, 0.3f, 0f);
            SetDamping(Body, 0.05f, 2f);
            if (Definition != null && Definition.SpinWheels)
                foreach (var t in GetComponentsInChildren<Transform>())
                    if (t != transform && t.name.ToLowerInvariant().Contains("wheel")) _wheels.Add(t);
        }

        public void SetSimulated(bool on)
        {
            _simulated = on;
            if (Body == null) Body = GetComponent<Rigidbody>();
            // Unsimulated vehicles still collide (kinematic) but are posed directly.
            if (!on)
            {
                if (!Body.isKinematic) { SetVelocity(Body, Vector3.zero); Body.angularVelocity = Vector3.zero; }
                Body.isKinematic = true;
            }
            else Body.isKinematic = false;
            Throttle = Steer = 0f;
            Brake = !on;
        }

        void FixedUpdate()
        {
            if (!_simulated || Body.isKinematic || Definition == null) return;
            float dt = Time.fixedDeltaTime;
            var t = transform;

            Grounded = Physics.Raycast(t.position + t.up * 0.5f, -t.up, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 v = GetVelocity(Body);
            float fwd = Vector3.Dot(v, t.forward);

            if (Grounded)
            {
                float target = Throttle > 0f ? Throttle * Definition.MaxSpeed : Throttle < 0f ? Throttle * Definition.ReverseSpeed : 0f;
                float accel = Brake ? Definition.BrakeDeceleration : Mathf.Approximately(Throttle, 0f) ? 3f : Definition.Acceleration;
                if (Brake) target = 0f;
                fwd = Mathf.MoveTowards(fwd, target, accel * dt);

                Vector3 lateral = Vector3.Dot(v, t.right) * t.right;
                lateral = Vector3.Lerp(lateral, Vector3.zero, Mathf.Clamp01(Definition.Grip * dt));
                float vertical = Vector3.Dot(v, t.up);
                SetVelocity(Body, t.forward * fwd + lateral + t.up * vertical);

                float steerFactor = Mathf.Clamp(fwd / 4f, -1f, 1f);
                float yaw = Steer * Definition.SteerDegreesPerSecond * steerFactor * dt;
                Body.MoveRotation(Body.rotation * Quaternion.Euler(0f, yaw, 0f));
            }
            ForwardSpeed = fwd;

            // Auto-recover when flipped.
            if (Vector3.Dot(t.up, Vector3.up) < 0.2f)
            {
                _upsideDownTimer += dt;
                if (_upsideDownTimer > 2.5f)
                {
                    _upsideDownTimer = 0f;
                    Body.MoveRotation(Quaternion.Euler(0f, t.eulerAngles.y, 0f));
                    Body.MovePosition(t.position + Vector3.up * 1.5f);
                    SetVelocity(Body, Vector3.zero);
                }
            }
            else _upsideDownTimer = 0f;
        }

        void Update()
        {
            if (_wheels.Count == 0) return;
            float speed = _simulated && Body != null && !Body.isKinematic ? ForwardSpeed : _posedSpeed;
            float deg = speed / 0.35f * Mathf.Rad2Deg * Time.deltaTime;
            for (int i = 0; i < _wheels.Count; i++) _wheels[i].Rotate(deg, 0f, 0f, Space.Self);
        }

        float _posedSpeed;
        public void SetPosedSpeed(float s) => _posedSpeed = s;

        // ---- Occupants ----------------------------------------------------------------------

        public Vector3 SeatWorldPosition => transform.TransformPoint(Definition != null ? Definition.DriverSeat : Vector3.up);
        public Vector3 ExitWorldPosition => transform.TransformPoint(Definition != null ? Definition.ExitPoint : Vector3.left * 2f);

        public bool Enter(Actor character)
        {
            if (character == null || Occupant != null || character.Kind != ActorKind.Character) return false;
            Occupant = character;
            character.CurrentVehicle = this;
            if (character.Motor != null) character.Motor.SetSimulated(false);
            character.transform.SetParent(transform, true);
            character.transform.SetPositionAndRotation(SeatWorldPosition, transform.rotation);
            character.SetVisible(false);
            var bridge = character.Model != null ? character.Model.GetComponent<CharacterAnimatorBridge>() : null;
            if (bridge != null) bridge.SetSeated(true);
            return true;
        }

        public void Exit()
        {
            var c = Occupant;
            if (c == null) return;
            Occupant = null;
            c.CurrentVehicle = null;
            c.transform.SetParent(null, true);
            Vector3 exit = ExitWorldPosition;
            if (Physics.Raycast(exit + Vector3.up * 3f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                exit = hit.point;
            if (c.Motor != null) c.Motor.Teleport(exit, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            else c.transform.position = exit;
            c.SetVisible(true);
            var bridge = c.Model != null ? c.Model.GetComponent<CharacterAnimatorBridge>() : null;
            if (bridge != null) bridge.SetSeated(false);
            if (c.Motor != null && !(c.Driver is IPosingDriver) && c.Driver != null) c.Motor.SetSimulated(true);
            Throttle = Steer = 0f;
            Brake = true;
        }

        /// <summary>Removes the occupant without teleporting (used when actors get posed by playback).</summary>
        public void ReleaseOccupantSilently()
        {
            var c = Occupant;
            if (c == null) return;
            Occupant = null;
            c.CurrentVehicle = null;
            c.transform.SetParent(null, true);
        }

        // ---- Unity 6 API compatibility ------------------------------------------------------

        public static Vector3 GetVelocity(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody rb, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        static void SetDamping(Rigidbody rb, float linear, float angular)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = linear;
            rb.angularDamping = angular;
#else
            rb.drag = linear;
            rb.angularDrag = angular;
#endif
        }
    }
}
