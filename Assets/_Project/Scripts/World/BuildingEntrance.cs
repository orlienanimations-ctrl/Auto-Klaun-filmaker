using UnityEngine;

namespace PMW.World
{
    /// <summary>
    /// Put on a door/marker of a building in your map. Interact (E) → "Betreten" → the character appears in the
    /// assigned interior. Add via PMW Control Center → Gebäude oder Add Component.
    /// </summary>
    public sealed class BuildingEntrance : MonoBehaviour
    {
        public InteriorDefinition Interior;
        [Tooltip("Text im Interaktionsmenü (leer = „Betreten: <Name>“).")]
        public string Label;
        [Tooltip("Wo man beim Verlassen wieder erscheint (leer = 1,5 m vor diesem Objekt).")]
        public Transform ReturnPoint;
        [Tooltip("Reichweite für das Interaktionsmenü (m).")]
        public float Range = 3f;

        public string MenuLabel => !string.IsNullOrEmpty(Label) ? Label : "Betreten: " + (Interior != null ? Interior.Label : "?");

        public Pose ReturnPose
        {
            get
            {
                if (ReturnPoint != null) return new Pose(ReturnPoint.position, ReturnPoint.rotation);
                var p = transform.position + transform.forward * 1.5f;
                return new Pose(p, Quaternion.LookRotation(transform.forward, Vector3.up));
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.4f, 1f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(1f, 2f, 0.2f));
            Gizmos.DrawLine(transform.position + Vector3.up, ReturnPose.position + Vector3.up);
        }
    }
}
