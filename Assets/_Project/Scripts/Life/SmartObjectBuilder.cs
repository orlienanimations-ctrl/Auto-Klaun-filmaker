using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>Creates Smart Objects and their slots from a rule/layout and the object's mesh bounds.</summary>
    public static class SmartObjectBuilder
    {
        /// <summary>Adds (or updates) a SmartObject on <paramref name="go"/> according to a rule.</summary>
        public static SmartObject Apply(GameObject go, SmartObjectRule rule)
        {
            var so = go.GetComponent<SmartObject>();
            if (so == null) so = go.AddComponent<SmartObject>();
            foreach (var a in rule.Activities) if (a != null && !so.Activities.Contains(a)) so.Activities.Add(a);
            so.AutoLayout = rule.Layout;
            so.AutoFrontDistance = rule.FrontDistance;
            if (string.IsNullOrEmpty(so.DisplayName)) so.DisplayName = rule.Name;
            if (rule.Activities.Exists(a => a != null && a.Id == "door") && go.GetComponent<DoorBehaviour>() == null)
                go.AddComponent<DoorBehaviour>();
            return so;
        }

        /// <summary>Local-space bounds of the object's meshes (falls back to a 1 m box).</summary>
        public static Bounds LocalBounds(Transform t)
        {
            if (ActorFactory.TryGetLocalMeshBounds(t, t, out var b)) return b;
            return new Bounds(new Vector3(0f, 0.5f, 0f), Vector3.one);
        }

        /// <summary>Creates child slot objects for a layout. Forward of the object = +Z (local).</summary>
        public static List<SmartObjectSlot> CreateSlots(SmartObject so, SlotLayout layout, float frontDistance)
        {
            var t = so.transform;
            var b = LocalBounds(t);
            var list = new List<SmartObjectSlot>();
            var s = t.lossyScale;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(s.x)), sz = Mathf.Max(0.0001f, Mathf.Abs(s.z));

            SmartObjectSlot Make(string name, Vector3 localPos, float localYaw, Vector3 approachLocal)
            {
                var go = new GameObject(name);
                go.transform.SetParent(t, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
                // Keep the slot unscaled so offsets are in metres.
                var ls = go.transform.lossyScale;
                go.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.z)));
                var slot = go.AddComponent<SmartObjectSlot>();
                slot.ApproachOffset = approachLocal;
                list.Add(slot);
                return slot;
            }

            float floor = b.min.y;
            switch (layout)
            {
                case SlotLayout.Seat:
                    Make("Slot_Sitz", new Vector3(b.center.x, floor, b.center.z), 0f, new Vector3(0f, 0f, 0.7f));
                    break;
                case SlotLayout.Bench:
                {
                    bool alongX = b.size.x * sx >= b.size.z * sz;
                    float length = alongX ? b.size.x * sx : b.size.z * sz;
                    int count = Mathf.Clamp(Mathf.FloorToInt(length / 0.75f), 1, 6);
                    for (int i = 0; i < count; i++)
                    {
                        float k = (i + 0.5f) / count - 0.5f;
                        Vector3 p = alongX ? new Vector3(b.center.x + k * b.size.x, floor, b.center.z)
                                           : new Vector3(b.center.x, floor, b.center.z + k * b.size.z);
                        Make("Slot_Sitz_" + (i + 1), p, alongX ? 0f : 90f, new Vector3(0f, 0f, 0.7f));
                    }
                    break;
                }
                case SlotLayout.Bed:
                {
                    bool alongZ = b.size.z * sz >= b.size.x * sx;
                    float top = b.max.y - 0.08f / Mathf.Max(0.0001f, Mathf.Abs(s.y));
                    float side = (alongZ ? b.extents.x * sx : b.extents.z * sz) + 0.5f;
                    Make("Slot_Liegen", new Vector3(b.center.x, top, b.center.z), alongZ ? 0f : 90f,
                         new Vector3(side, -(top - floor) * Mathf.Abs(s.y), 0f));
                    break;
                }
                case SlotLayout.Around:
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float yaw = i * 90f;
                        var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                        float ext = (i % 2 == 0 ? b.extents.z * sz : b.extents.x * sx) + frontDistance;
                        var local = b.center + new Vector3(dir.x / sx, 0f, dir.z / sz) * ext;
                        local.y = floor;
                        Make("Slot_" + (i + 1), local, yaw + 180f, new Vector3(0f, 0f, -0.2f));
                    }
                    break;
                }
                default: // Front
                {
                    var local = new Vector3(b.center.x, floor, b.max.z + frontDistance / sz);
                    Make("Slot_Vorne", local, 180f, new Vector3(0f, 0f, -0.2f));
                    break;
                }
            }
            return list;
        }
    }
}
