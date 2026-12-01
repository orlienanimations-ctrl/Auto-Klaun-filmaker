using UnityEngine;

namespace PMW.World
{
    /// <summary>Exit door inside an interior prefab. Interact (E) → "Verlassen". Its position is also the entry point.</summary>
    public sealed class InteriorExit : MonoBehaviour
    {
        public string Label = "Verlassen";
        public float Range = 3f;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.4f, 1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.4f);
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward);
        }
    }
}
