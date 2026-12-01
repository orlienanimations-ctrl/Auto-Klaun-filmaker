using System;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;
using UnityEngine.InputSystem;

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
            Vector3 move = Vector3.zero;
            if (PMWInput.KeyHeld(Key.W)) move += Vector3.forward;
            if (PMWInput.KeyHeld(Key.S)) move += Vector3.back;
            if (PMWInput.KeyHeld(Key.A)) move += Vector3.left;
            if (PMWInput.KeyHeld(Key.D)) move += Vector3.right;
            Vector3 world = rot * move;
            if (PMWInput.KeyHeld(Key.E)) world += Vector3.up;
            if (PMWInput.KeyHeld(Key.Q)) world += Vector3.down;
            float speed = Speed * (PMWInput.Shift ? 4f : 1f);
            _pos += world * speed * dt;

            pose = new CameraPose(_pos, rot, FieldOfView);
            return true;
        }
    }

    public enum SelectionKind { None, Actor, Prop, Camera }

    /// <summary>
    /// Director-mode picking and manipulation.
    /// Click = select · G = grab/move along the ground · hold R + mouse = rotate · PgUp/PgDn = height · Del = delete · F = focus.
    /// </summary>
    public sealed class DirectorTools : MonoBehaviour
    {
        public bool Active;
        public LayerMask PickMask = ~0;

        public SelectionKind Kind { get; private set; }
        public Actor SelectedActor { get; private set; }
        public PlacedProp SelectedProp { get; private set; }
        public FilmCamera SelectedCamera { get; private set; }
        public bool Grabbing { get; private set; }

        public event Action SelectionChanged;
        /// <summary>Raised for Delete on a selection. The App decides what deleting an actor means.</summary>
        public event Action<SelectionKind, UnityEngine.Object> DeleteRequested;

        void Awake() => Services.Register(this);
        void OnDestroy() => Services.Unregister(this);

        public Transform SelectedTransform =>
            Kind == SelectionKind.Actor && SelectedActor != null ? SelectedActor.transform :
            Kind == SelectionKind.Prop && SelectedProp != null ? SelectedProp.transform :
            Kind == SelectionKind.Camera && SelectedCamera != null ? SelectedCamera.transform : null;

        public string SelectedLabel =>
            Kind == SelectionKind.Actor && SelectedActor != null ? SelectedActor.Label :
            Kind == SelectionKind.Prop && SelectedProp != null ? SelectedProp.name :
            Kind == SelectionKind.Camera && SelectedCamera != null ? SelectedCamera.Label : "–";

        public void Select(Actor a) { Clear(false); if (a != null) { Kind = SelectionKind.Actor; SelectedActor = a; } SelectionChanged?.Invoke(); }
        public void Select(PlacedProp p) { Clear(false); if (p != null) { Kind = SelectionKind.Prop; SelectedProp = p; } SelectionChanged?.Invoke(); }
        public void Select(FilmCamera c) { Clear(false); if (c != null) { Kind = SelectionKind.Camera; SelectedCamera = c; } SelectionChanged?.Invoke(); }
        public void ClearSelection() => Clear(true);

        void Clear(bool notify)
        {
            Kind = SelectionKind.None;
            SelectedActor = null;
            SelectedProp = null;
            SelectedCamera = null;
            Grabbing = false;
            if (notify) SelectionChanged?.Invoke();
        }

        public void StartGrab() { if (SelectedTransform != null) Grabbing = true; }

        void Update()
        {
            if (!Active) { Grabbing = false; return; }
            var cam = Camera.main;
            if (cam == null) return;

            if (Kind != SelectionKind.None && SelectedTransform == null) Clear(true);

            if (Grabbing)
            {
                UpdateGrab(cam);
                return;
            }

            if (PMWInput.LeftClick) Pick(cam);
            var t = SelectedTransform;
            if (t == null) return;

            if (PMWInput.KeyPressed(Key.G)) StartGrab();
            if (PMWInput.KeyHeld(Key.R))
                t.Rotate(0f, PMWInput.MouseDelta.x * 0.4f, 0f, Space.World);
            float h = 0f;
            if (PMWInput.KeyHeld(Key.PageUp)) h += 1f;
            if (PMWInput.KeyHeld(Key.PageDown)) h -= 1f;
            if (h != 0f) t.position += Vector3.up * h * 2f * Time.unscaledDeltaTime;
            if (PMWInput.KeyPressed(Key.Delete)) RequestDelete();
            if (PMWInput.KeyPressed(Key.F) && Services.TryGet<FlyCamera>(out var fly)) fly.Focus(t.position);
            if (Kind == SelectionKind.Camera && SelectedCamera != null) SelectedCamera.SyncFromTransform();
        }

        public void RequestDelete()
        {
            UnityEngine.Object o = Kind == SelectionKind.Actor ? SelectedActor : Kind == SelectionKind.Prop ? (UnityEngine.Object)SelectedProp : SelectedCamera;
            if (o != null) DeleteRequested?.Invoke(Kind, o);
        }

        void UpdateGrab(Camera cam)
        {
            var t = SelectedTransform;
            if (t == null) { Grabbing = false; return; }
            var ray = cam.ScreenPointToRay(PMWInput.MousePosition);
            var hits = Physics.RaycastAll(ray, 2000f, PickMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3? point = null;
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(t)) continue;
                if (hit.distance < best) { best = hit.distance; point = hit.point; }
            }
            if (point.HasValue)
            {
                Vector3 p = point.Value;
                if (Kind == SelectionKind.Camera) p += Vector3.up * 1.6f;
                if (Kind == SelectionKind.Actor && SelectedActor.Motor != null && SelectedActor.Motor.Simulated)
                    SelectedActor.Motor.Teleport(p, t.rotation);
                else t.position = p;
            }
            if (PMWInput.LeftClick || PMWInput.KeyPressed(Key.G) || PMWInput.KeyPressed(Key.Enter)) Grabbing = false;
            if (PMWInput.KeyHeld(Key.R)) t.Rotate(0f, PMWInput.MouseDelta.x * 0.4f, 0f, Space.World);
            if (Kind == SelectionKind.Camera && SelectedCamera != null) SelectedCamera.SyncFromTransform();
        }

        void Pick(Camera cam)
        {
            var ray = cam.ScreenPointToRay(PMWInput.MousePosition);
            if (!Physics.Raycast(ray, out var hit, 2000f, PickMask, QueryTriggerInteraction.Collide)) { ClearSelection(); return; }
            var fc = hit.collider.GetComponentInParent<FilmCamera>();
            if (fc != null) { Select(fc); return; }
            var actor = hit.collider.GetComponentInParent<Actor>();
            if (actor != null) { Select(actor); return; }
            var prop = hit.collider.GetComponentInParent<PlacedProp>();
            if (prop != null) { Select(prop); return; }
            ClearSelection();
        }
    }
}
