using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// CharacterController-based locomotion. Drivers only set intentions (move direction, sprint, jump);
    /// the motor turns them into movement. Disabled while an actor is posed by playback.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        public float WalkSpeed = 2f;
        public float RunSpeed = 5.5f;
        public float JumpHeight = 1.1f;
        public float Gravity = -20f;
        public float Acceleration = 14f;
        public float TurnSpeed = 720f;
        [Tooltip("Admin: Faktor auf Lauf- und Renngeschwindigkeit.")]
        public float SpeedMultiplier = 1f;
        [Tooltip("Admin: Flugmodus (keine Schwerkraft, hoch/runter per SetVerticalInput).")]
        public bool Flying;

        public CharacterController Controller { get; private set; }
        public bool Grounded { get; private set; } = true;
        public float VerticalSpeed => _vy;
        public float Speed => new Vector2(_velocity.x, _velocity.z).magnitude;
        /// <summary>Current horizontal velocity (m/s).</summary>
        public Vector3 Velocity => _velocity;
        public bool Simulated { get; private set; } = true;
        public event System.Action Jumped;

        Vector3 _moveInput;
        bool _sprint;
        bool _jumpRequested;
        Vector3 _velocity;
        float _vy;
        float _speedOverride = -1f;

        void Awake() => Controller = GetComponent<CharacterController>();

        /// <param name="worldDirection">Desired direction on the ground plane, magnitude 0..1.</param>
        public void SetMoveInput(Vector3 worldDirection, bool sprint)
        {
            worldDirection.y = 0f;
            _moveInput = Vector3.ClampMagnitude(worldDirection, 1f);
            _sprint = sprint;
        }

        public void RequestJump() => _jumpRequested = true;

        float _verticalInput;
        /// <summary>-1..1, only used while flying.</summary>
        public void SetVerticalInput(float v) => _verticalInput = Mathf.Clamp(v, -1f, 1f);

        public void ClearInput()
        {
            _moveInput = Vector3.zero;
            _sprint = false;
            _jumpRequested = false;
            _velocity = Vector3.zero;
            _vy = 0f;
        }

        /// <summary>Used by playback to feed the animator with the recorded speed.</summary>
        public void SetPosedSpeed(float speed) => _speedOverride = speed;
        public float AnimatorSpeed => _speedOverride >= 0f && !Simulated ? _speedOverride : Speed;

        public void SetSimulated(bool on)
        {
            Simulated = on;
            if (Controller != null) Controller.enabled = on;
            if (on) _speedOverride = -1f;
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            bool was = Controller.enabled;
            Controller.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            Controller.enabled = was;
            _velocity = Vector3.zero;
            _vy = 0f;
        }

        void Update()
        {
            if (!Simulated || !Controller.enabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float targetSpeed = _moveInput.magnitude * (_sprint ? RunSpeed : WalkSpeed) * Mathf.Max(0.05f, SpeedMultiplier);
            Vector3 targetVel = _moveInput.sqrMagnitude > 0.0001f ? _moveInput.normalized * targetSpeed : Vector3.zero;
            _velocity = Vector3.MoveTowards(_velocity, targetVel, Acceleration * dt);

            if (_moveInput.sqrMagnitude > 0.0001f)
            {
                var targetRot = Quaternion.LookRotation(_moveInput, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, TurnSpeed * dt);
            }

            if (Flying)
            {
                Grounded = false;
                _vy = _verticalInput * RunSpeed * Mathf.Max(0.05f, SpeedMultiplier);
                Controller.Move((_velocity + Vector3.up * _vy) * dt);
                return;
            }

            Grounded = Controller.isGrounded;
            if (Grounded && _vy < 0f) _vy = -2f;
            if (_jumpRequested && Grounded)
            {
                _vy = Mathf.Sqrt(2f * JumpHeight * -Gravity);
                Jumped?.Invoke();
            }
            _jumpRequested = false;
            _vy += Gravity * dt;

            Controller.Move((_velocity + Vector3.up * _vy) * dt);
        }
    }
}
