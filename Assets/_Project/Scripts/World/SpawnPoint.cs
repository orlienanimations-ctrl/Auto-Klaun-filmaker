using UnityEngine;

namespace PMW.World
{
    /// <summary>Spawn position for the player or actors. Menu: PMW > World > Add Spawn Point at Scene View.</summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        public string Id = "spawn";
        public bool IsPlayerStart = true;

        void OnDrawGizmos()
        {
            Gizmos.color = IsPlayerStart ? new Color(0.2f, 1f, 0.4f) : new Color(0.3f, 0.7f, 1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward * 1.5f);
        }
    }
}
