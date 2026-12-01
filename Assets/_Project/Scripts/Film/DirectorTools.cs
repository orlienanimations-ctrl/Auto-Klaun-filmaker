using System;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;

namespace PMW.Film
{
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

            if (PMWInput.Pressed(PMWInput.Grab)) StartGrab();
            if (PMWInput.Held(PMWInput.RotateHold))
                t.Rotate(0f, PMWInput.MouseDelta.x * 0.4f, 0f, Space.World);
            float h = 0f;
            if (PMWInput.Held(PMWInput.HeightUp)) h += 1f;
            if (PMWInput.Held(PMWInput.HeightDown)) h -= 1f;
            if (h != 0f) t.position += Vector3.up * h * 2f * Time.unscaledDeltaTime;
            if (PMWInput.Pressed(PMWInput.DeleteSelection)) RequestDelete();
            if (PMWInput.Pressed(PMWInput.Focus) && Services.TryGet<FlyCamera>(out var fly)) fly.Focus(t.position);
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
            if (PMWInput.LeftClick || PMWInput.Pressed(PMWInput.Grab) || PMWInput.Pressed(PMWInput.Confirm)) Grabbing = false;
            if (PMWInput.Held(PMWInput.RotateHold)) t.Rotate(0f, PMWInput.MouseDelta.x * 0.4f, 0f, Space.World);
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
