using System.Collections.Generic;
using UnityEngine;

namespace PMW.Core
{
    public struct CameraPose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float FieldOfView;

        public CameraPose(Vector3 p, Quaternion r, float fov) { Position = p; Rotation = r; FieldOfView = fov; }

        public static CameraPose Lerp(CameraPose a, CameraPose b, float t) => new CameraPose(
            Vector3.Lerp(a.Position, b.Position, t),
            Quaternion.Slerp(a.Rotation, b.Rotation, t),
            Mathf.Lerp(a.FieldOfView, b.FieldOfView, t));

        public static CameraPose FromTransform(Transform t, float fov) => new CameraPose(t.position, t.rotation, fov);
    }

    /// <summary>
    /// Anything that can drive the single main camera: third-person cam, fly cam, film camera cuts, menu orbit.
    /// The CameraRig asks only the highest-priority active source.
    /// </summary>
    public interface ICameraPoseSource
    {
        int Priority { get; }
        bool IsActive { get; }
        /// <summary>True = jump to this source immediately instead of blending.</summary>
        bool CutOnActivate { get; }
        bool TryGetPose(float deltaTime, out CameraPose pose);
    }

    /// <summary>Lives on the main camera. Single authority over camera position/rotation/FOV.</summary>
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public float BlendSeconds = 0.6f;

        static readonly List<ICameraPoseSource> s_Sources = new List<ICameraPoseSource>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Sources.Clear();

        public static void Register(ICameraPoseSource s) { if (s != null && !s_Sources.Contains(s)) s_Sources.Add(s); }
        public static void Unregister(ICameraPoseSource s) => s_Sources.Remove(s);

        public Camera Camera { get; private set; }
        public ICameraPoseSource ActiveSource { get; private set; }
        public CameraPose CurrentPose { get; private set; }

        CameraPose _blendFrom;
        float _blendT = 1f;

        void Awake()
        {
            Camera = GetComponent<Camera>();
            CurrentPose = CameraPose.FromTransform(transform, Camera.fieldOfView);
            Services.Register(this);
        }

        void OnDestroy() => Services.Unregister(this);

        void LateUpdate() => Step(Time.unscaledDeltaTime);

        /// <summary>Evaluates the active source and applies it immediately (used by the exporter).</summary>
        public void ApplyNow(float dt = 0f, bool noBlend = true)
        {
            if (noBlend) _blendT = 1f;
            Step(dt);
        }

        void Step(float dt)
        {
            var src = PickSource();
            if (src != ActiveSource)
            {
                _blendFrom = CurrentPose;
                _blendT = (src == null || src.CutOnActivate || ActiveSource == null) ? 1f : 0f;
                ActiveSource = src;
            }
            if (src == null || !src.TryGetPose(dt, out var target)) return;

            if (_blendT < 1f)
            {
                _blendT = Mathf.Min(1f, _blendT + (BlendSeconds > 0f ? dt / BlendSeconds : 1f));
                float s = _blendT * _blendT * (3f - 2f * _blendT);
                target = CameraPose.Lerp(_blendFrom, target, s);
            }
            Apply(target);
        }

        void Apply(CameraPose p)
        {
            transform.SetPositionAndRotation(p.Position, p.Rotation);
            if (p.FieldOfView > 1f) Camera.fieldOfView = p.FieldOfView;
            CurrentPose = p;
        }

        static ICameraPoseSource PickSource()
        {
            ICameraPoseSource best = null;
            for (int i = s_Sources.Count - 1; i >= 0; i--)
            {
                var s = s_Sources[i];
                if (s == null || (s is Object o && o == null)) { s_Sources.RemoveAt(i); continue; }
                if (!s.IsActive) continue;
                if (best == null || s.Priority > best.Priority) best = s;
            }
            return best;
        }
    }
}
