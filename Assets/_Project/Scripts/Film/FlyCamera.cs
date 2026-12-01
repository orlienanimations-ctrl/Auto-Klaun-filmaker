using System;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;

namespace PMW.Film
{
    /// <summary>Free-flying director camera. RMB = look, WASD = move, Q/E = down/up, Shift = fast, wheel = speed.</summary>
    public sealed class FlyCamera : MonoBehaviour, ICameraPoseSource
    {
        public bool Active;
        public float Speed = 12f;
        public float FieldOfView = 60f;

        float _yaw, _pitch;
        Vector3 _pos;

        public int Priority => 40;
        public bool IsActive => Active;
        public bool CutOnActivate => false;

        void Awake() { CameraRig.Register(this); Services.Register(this); }
        void OnDestroy() { CameraRig.Unregister(this); Services.Unregister(this); }

        public void SetPose(Vector3 pos, Quaternion rot)
        {
            _pos = pos;
            var e = rot.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        public CameraPose Pose => new CameraPose(_pos, Quaternion.Euler(_pitch, _yaw, 0f), FieldOfView);

        public void Focus(Vector3 target, float distance = 6f)
        {
            var rot = Quaternion.Euler(Mathf.Clamp(_pitch, 10f, 40f), _yaw, 0f);
            SetPose(target - rot * Vector3.forward * distance, rot);
        }

        public bool TryGetPose(float dt, out CameraPose pose)
        {
            if (PMWInput.RightHeld)
            {
                var d = PMWInput.MouseDelta * PMWInput.MouseSensitivity;
                _yaw += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
            }
            if (!PMWInput.PointerOverUI)
            {
                float scroll = PMWInput.MouseScroll;
                if (Mathf.Abs(scroll) > 0.01f) Speed = Mathf.Clamp(Speed * (scroll > 0 ? 1.15f : 0.87f), 1f, 200f);
            }

            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector2 fly = PMWInput.FlyVector;
            Vector3 world = rot * new Vector3(fly.x, 0f, fly.y);
            if (PMWInput.Held(PMWInput.FlyUp)) world += Vector3.up;
            if (PMWInput.Held(PMWInput.FlyDown)) world += Vector3.down;
            float speed = Speed * (PMWInput.Held(PMWInput.FlyFast) ? 4f : 1f);
            _pos += world * speed * dt;

            pose = new CameraPose(_pos, rot, FieldOfView);
            return true;
        }
    }
}
