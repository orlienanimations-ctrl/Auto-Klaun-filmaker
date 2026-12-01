using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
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

            Vector2 look = PlayerCharacterDriver.Suspended ? Vector2.zero : PMWInput.LookDelta(dt); // no camera turn while a menu is open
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
