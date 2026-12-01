using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// A place where a character performs an activity at a Smart Object. Position + blue arrow (forward) =
    /// where the character stands/sits and which way it faces. The green sphere is the approach point.
    /// Add as child of a SmartObject (or let the SmartObject generate slots automatically).
    /// </summary>
    public sealed class SmartObjectSlot : MonoBehaviour
    {
        [Tooltip("Nur für diese Aktivitäten verwenden (leer = alle Aktivitäten des Objekts).")]
        public List<ActivityDefinition> OnlyFor = new List<ActivityDefinition>();
        [Tooltip("Anlaufpunkt relativ zum Slot (lokal). Die Figur läuft erst dorthin und rutscht dann auf den Slot.")]
        public Vector3 ApproachOffset = new Vector3(0f, 0f, 0.7f);

        public Vector3 ApproachPosition => transform.TransformPoint(ApproachOffset);
        public Pose UsePose => new Pose(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));

        public bool Supports(ActivityDefinition a) => OnlyFor == null || OnlyFor.Count == 0 || (a != null && OnlyFor.Contains(a));

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.15f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward * 0.5f);
            Gizmos.color = new Color(0.3f, 1f, 0.4f);
            Gizmos.DrawWireSphere(ApproachPosition + Vector3.up * 0.05f, 0.1f);
            Gizmos.DrawLine(ApproachPosition, transform.position);
        }
    }
}
