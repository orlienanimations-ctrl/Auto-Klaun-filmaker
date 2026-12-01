using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Film
{
    [Serializable]
    public sealed class FilmCameraData
    {
        public string Id;
        public string Name;
        public Vector3 Position;
        public Quaternion Rotation;
        public float FocalLength = 35f;
        public string FollowActorId;
        public Vector3 FollowOffset;
        public string LookAtActorId;
        public float LookHeight = 1.5f;
        public float Handheld;
        public Vector3 DollyEndPosition;
        public Quaternion DollyEndRotation = Quaternion.identity;
        public float DollyEndFocalLength = 35f;
        public bool HasDollyEnd;
    }

    /// <summary>
    /// A placeable film camera. Not a real Camera component: it only provides a pose that the single
    /// main camera adopts (via CameraRig) when this camera is "on air". Evaluation is deterministic so
    /// previews and exports are identical.
    /// </summary>
    public sealed class FilmCamera : MonoBehaviour
    {
        public const float SensorHeightMm = 24f;

        public FilmCameraData Data = new FilmCameraData();
        GameObject _visual;

        public string Id => Data.Id;
        public string Label => string.IsNullOrEmpty(Data.Name) ? Data.Id : Data.Name;

        public static float FocalToFov(float focalMm) =>
            2f * Mathf.Atan(SensorHeightMm / (2f * Mathf.Max(1f, focalMm))) * Mathf.Rad2Deg;

        public void SyncFromTransform()
        {
            Data.Position = transform.position;
            Data.Rotation = transform.rotation;
        }

        public void SyncToTransform() => transform.SetPositionAndRotation(Data.Position, Data.Rotation);

        public void SetFollow(Actor a)
        {
            SyncFromTransform();
            Data.FollowActorId = a != null ? a.Id : null;
            Data.FollowOffset = a != null ? Data.Position - a.transform.position : Vector3.zero;
        }

        public void SetLookAt(Actor a) => Data.LookAtActorId = a != null ? a.Id : null;

        public void SetDollyEndFromPose(CameraPose p)
        {
            Data.HasDollyEnd = true;
            Data.DollyEndPosition = p.Position;
            Data.DollyEndRotation = p.Rotation;
            Data.DollyEndFocalLength = Data.FocalLength;
        }

        /// <param name="shotProgress">0..1 inside the current shot (drives dolly moves).</param>
        /// <param name="time">Absolute sequence time (drives handheld noise).</param>
        public CameraPose Evaluate(float shotProgress, float time, bool useDolly)
        {
            SyncFromTransform();
            Vector3 pos = Data.Position;
            Quaternion rot = Data.Rotation;
            float focal = Data.FocalLength;

            if (useDolly && Data.HasDollyEnd)
            {
                float s = Mathf.Clamp01(shotProgress);
                s = s * s * (3f - 2f * s);
                pos = Vector3.Lerp(Data.Position, Data.DollyEndPosition, s);
                rot = Quaternion.Slerp(Data.Rotation, Data.DollyEndRotation, s);
                focal = Mathf.Lerp(Data.FocalLength, Data.DollyEndFocalLength, s);
            }

            var follow = ActorRegistry.Get(Data.FollowActorId);
            if (follow != null) pos = follow.transform.position + Data.FollowOffset;

            var look = ActorRegistry.Get(Data.LookAtActorId);
            if (look != null)
            {
                Vector3 target = look.transform.position + Vector3.up * Data.LookHeight;
                Vector3 dir = target - pos;
                if (dir.sqrMagnitude > 0.0001f) rot = Quaternion.LookRotation(dir, Vector3.up);
            }

            if (Data.Handheld > 0f)
            {
                float a = Data.Handheld;
                float nx = (Mathf.PerlinNoise(time * 0.9f, 0.37f) - 0.5f) * 2f * a;
                float ny = (Mathf.PerlinNoise(0.71f, time * 0.8f) - 0.5f) * 2f * a;
                float nz = (Mathf.PerlinNoise(time * 0.5f, time * 0.3f) - 0.5f) * a;
                rot *= Quaternion.Euler(nx, ny, nz);
            }
            return new CameraPose(pos, rot, FocalToFov(focal));
        }

        // ---- Visual gizmo (clickable in Director mode, hidden on air / in export) ---------------

        public void BuildVisual()
        {
            if (_visual != null) return;
            _visual = new GameObject("Visual");
            _visual.transform.SetParent(transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(_visual.transform, false);
            body.transform.localScale = new Vector3(0.3f, 0.35f, 0.5f);
            var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(lens.GetComponent<Collider>());
            lens.transform.SetParent(_visual.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lens.transform.localScale = new Vector3(0.18f, 0.12f, 0.18f);
            foreach (var r in _visual.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var mat = new Material(r.sharedMaterial) { color = new Color(0.95f, 0.75f, 0.1f) };
                r.sharedMaterial = mat;
            }
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.4f, 0.4f, 0.8f);
            col.center = new Vector3(0f, 0f, 0.1f);
            col.isTrigger = true;
        }

        public void SetVisualVisible(bool visible)
        {
            if (_visual != null && _visual.activeSelf != visible) _visual.SetActive(visible);
        }
    }

    /// <summary>Creates, finds, saves and restores film cameras.</summary>
    public sealed class FilmCameraService
    {
        readonly List<FilmCamera> _cams = new List<FilmCamera>();
        Transform _root;
        bool _gizmos = true;

        public IReadOnlyList<FilmCamera> Cameras { get { _cams.RemoveAll(c => c == null); return _cams; } }

        Transform Root
        {
            get
            {
                if (_root == null) _root = new GameObject("[PMW_FilmCameras]").transform;
                return _root;
            }
        }

        public FilmCamera Create(CameraPose pose, float focal = 35f, string name = null, string id = null)
        {
            var data = new FilmCameraData
            {
                Id = string.IsNullOrEmpty(id) ? PMWId.New("cam") : id,
                Name = string.IsNullOrEmpty(name) ? "Kamera " + (Cameras.Count + 1) : name,
                Position = pose.Position,
                Rotation = pose.Rotation,
                FocalLength = focal,
                DollyEndFocalLength = focal
            };
            return CreateFromData(data);
        }

        public FilmCamera CreateFromData(FilmCameraData data)
        {
            var go = new GameObject("FilmCamera_" + data.Name);
            go.transform.SetParent(Root, false);
            var fc = go.AddComponent<FilmCamera>();
            fc.Data = data;
            fc.SyncToTransform();
            fc.BuildVisual();
            fc.SetVisualVisible(_gizmos);
            _cams.Add(fc);
            return fc;
        }

        public FilmCamera Find(string id)
        {
            foreach (var c in Cameras) if (c.Id == id) return c;
            return null;
        }

        public void Remove(FilmCamera c)
        {
            if (c == null) return;
            _cams.Remove(c);
            UnityEngine.Object.Destroy(c.gameObject);
        }

        public void Clear()
        {
            foreach (var c in _cams) if (c != null) UnityEngine.Object.Destroy(c.gameObject);
            _cams.Clear();
        }

        public void SetGizmosVisible(bool visible)
        {
            _gizmos = visible;
            foreach (var c in Cameras) c.SetVisualVisible(visible);
        }

        public List<FilmCameraData> Capture()
        {
            var list = new List<FilmCameraData>();
            foreach (var c in Cameras) { c.SyncFromTransform(); list.Add(c.Data); }
            return list;
        }

        public void Restore(List<FilmCameraData> data)
        {
            Clear();
            if (data == null) return;
            foreach (var d in data) CreateFromData(d);
        }
    }
}
