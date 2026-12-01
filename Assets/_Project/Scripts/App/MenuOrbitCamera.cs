using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Film;
using PMW.Gameplay;
using PMW.Media;
using PMW.Recording;
using PMW.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.App
{
    /// <summary>Slow orbit over the world behind the main menu.</summary>
    public sealed class MenuOrbitCamera : MonoBehaviour, ICameraPoseSource
    {
        public bool Active;
        public WorldRoot World;
        float _angle;

        public int Priority => 10;
        public bool IsActive => Active;
        public bool CutOnActivate => true;

        void Awake() => CameraRig.Register(this);
        void OnDestroy() => CameraRig.Unregister(this);

        public bool TryGetPose(float dt, out CameraPose pose)
        {
            Vector3 c = World != null ? World.MenuCenter : Vector3.zero;
            float r = World != null ? World.MenuOrbitRadius : 60f;
            float h = World != null ? World.MenuOrbitHeight : 35f;
            _angle += (World != null ? World.MenuOrbitSpeed : 4f) * dt;
            var pos = c + Quaternion.Euler(0f, _angle, 0f) * new Vector3(0f, h, -r);
            pose = new CameraPose(pos, Quaternion.LookRotation(c - pos), 55f);
            return true;
        }
    }
}
