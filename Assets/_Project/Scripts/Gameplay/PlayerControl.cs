using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    /// <summary>Player input → character motor (camera-relative). Emotes are published so takes record them.</summary>
    public sealed class PlayerCharacterDriver : IActorDriver
    {
        public string Name => "Player";
        Actor _actor;
        CharacterMotor _motor;
        CharacterAnimatorBridge _bridge;

        public void Attach(Actor actor)
        {
            _actor = actor;
            _motor = actor.Motor;
            _bridge = actor.Model != null ? actor.Model.GetComponent<CharacterAnimatorBridge>() : null;
        }

        public void Detach()
        {
            if (_motor != null) _motor.SetMoveInput(Vector3.zero, false);
            _actor = null; _motor = null; _bridge = null;
        }

        public void Tick(float dt)
        {
            if (_motor == null) return;
            var cam = Camera.main;
            Vector2 mv = PMWInput.MoveVector;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            _motor.SetMoveInput(fwd * mv.y + right * mv.x, PMWInput.Held(PMWInput.Sprint));
            if (PMWInput.Pressed(PMWInput.Jump))
            {
                _motor.RequestJump();
                EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Jump });
            }

            int emote = PMWInput.Pressed(PMWInput.Emote1) ? 1 : PMWInput.Pressed(PMWInput.Emote2) ? 2 :
                        PMWInput.Pressed(PMWInput.Emote3) ? 3 : PMWInput.Pressed(PMWInput.Emote4) ? 4 : 0;
            if (emote > 0)
            {
                _bridge?.PlayEmote(emote);
                EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Emote, Payload = emote.ToString() });
            }
        }
    }

    /// <summary>Player input → vehicle. W/S throttle, A/D steer, Space brake.</summary>
    public sealed class PlayerVehicleDriver : IActorDriver
    {
        public string Name => "Player (Fahrzeug)";
        VehicleController _v;

        public void Attach(Actor actor) => _v = actor.Vehicle;

        public void Detach()
        {
            if (_v != null) { _v.Throttle = 0f; _v.Steer = 0f; _v.Brake = true; }
            _v = null;
        }

        public void Tick(float dt)
        {
            if (_v == null) return;
            Vector2 mv = PMWInput.MoveVector;
            _v.Throttle = mv.y;
            _v.Steer = mv.x;
            _v.Brake = PMWInput.Held(PMWInput.Jump);
        }
    }

    /// <summary>Orbit camera behind the controlled actor with wall collision.</summary>
    public sealed class ThirdPersonCamera : MonoBehaviour, ICameraPoseSource
    {
        public bool Active;
        public Actor Target;
        public float Distance = 4.5f;
        public float Height = 1.6f;
        public float MinDistance = 1.5f, MaxDistance = 12f;
        public float FieldOfView = 60f;
        public LayerMask CollisionMask = ~0;

        float _yaw, _pitch = 12f;
        float _currentDistance;

        public int Priority => 30;
        public bool IsActive => Active && Target != null;
        public bool CutOnActivate => false;

        void Awake() { CameraRig.Register(this); Services.Register(this); }
        void OnDestroy() { CameraRig.Unregister(this); Services.Unregister(this); }

        public void SnapBehindTarget()
        {
            if (Target == null) return;
            _yaw = Target.transform.eulerAngles.y;
            _pitch = 12f;
            _currentDistance = EffectiveDistance;
        }

        float EffectiveDistance
        {
            get
            {
                var v = Target != null ? Target.Vehicle : null;
                return v != null && v.Definition != null ? v.Definition.CameraDistance : Distance;
            }
        }

        float EffectiveHeight
        {
            get
            {
                var v = Target != null ? Target.Vehicle : null;
                return v != null && v.Definition != null ? v.Definition.CameraHeight : Height;
            }
        }

        public bool TryGetPose(float dt, out CameraPose pose)
        {
            pose = default;
            if (Target == null) return false;

            Vector2 look = PMWInput.LookDelta(dt);
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, -30f, 70f);
            if (!PMWInput.PointerOverUI)
            {
                float zoom = PMWInput.Zoom != null ? PMWInput.Zoom.ReadValue<float>() : 0f;
                if (Mathf.Abs(zoom) > 0.01f) Distance = Mathf.Clamp(Distance - Mathf.Sign(zoom) * 0.5f, MinDistance, MaxDistance);
            }

            // Vehicles: drift the camera behind the car when the player is not looking around.
            var veh = Target.Vehicle;
            if (veh != null && look.sqrMagnitude < 0.0001f && Mathf.Abs(veh.ForwardSpeed) > 2f)
                _yaw = Mathf.LerpAngle(_yaw, Target.transform.eulerAngles.y, 2f * dt);

            Vector3 pivot = Target.transform.position + Vector3.up * EffectiveHeight;
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            float want = EffectiveDistance;
            float dist = want;
            foreach (var hit in Physics.SphereCastAll(pivot, 0.25f, rot * Vector3.back, want, CollisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(Target.transform) || hit.distance <= 0f) continue;
                dist = Mathf.Min(dist, Mathf.Max(0.5f, hit.distance - 0.1f));
            }
            _currentDistance = dist < _currentDistance ? dist : Mathf.Lerp(_currentDistance, dist, 1f - Mathf.Exp(-6f * dt));

            pose = new CameraPose(pivot - rot * Vector3.forward * _currentDistance, rot, FieldOfView);
            return true;
        }
    }
}
