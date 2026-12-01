using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PMW.World
{
    /// <summary>
    /// A box-shaped region of the (huge) world that gets a baked NavMesh for NPCs.
    /// Works without the AI Navigation package. Bake via the inspector button or PMW > World > Bake All Nav Areas.
    /// </summary>
    public sealed class NavArea : MonoBehaviour
    {
        public Vector3 Size = new Vector3(300f, 80f, 300f);
        [Tooltip("Physics colliders are faster and usually cleaner than render meshes on imported city maps.")]
        public bool UseColliders = true;
        public LayerMask IncludedLayers = ~0;
        [Tooltip("Baked data asset. Created by the bake button.")]
        public NavMeshData Data;

        NavMeshDataInstance _instance;

        public Bounds WorldBounds => new Bounds(transform.position, Size);

        void OnEnable() => AddData();
        void OnDisable() => RemoveData();

        public void AddData()
        {
            RemoveData();
            if (Data != null) _instance = NavMesh.AddNavMeshData(Data, transform.position, Quaternion.identity);
        }

        public void RemoveData()
        {
            if (_instance.valid) _instance.Remove();
        }

        /// <summary>Builds new NavMeshData for this area (usable at edit time and at runtime).</summary>
        public NavMeshData Build()
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            NavMeshBuilder.CollectSources(WorldBounds, IncludedLayers,
                UseColliders ? NavMeshCollectGeometry.PhysicsColliders : NavMeshCollectGeometry.RenderMeshes,
                0, markups, sources);

            var settings = NavMesh.GetSettingsByID(0);
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, Size),
                transform.position, Quaternion.identity);
            if (data != null) data.name = "NavMesh_" + name;
            return data;
        }

        public bool Contains(Vector3 p) => WorldBounds.Contains(p);

        public static bool RandomPoint(Vector3 center, float radius, out Vector3 result)
        {
            for (int i = 0; i < 12; i++)
            {
                var rnd = center + Random.insideUnitSphere * radius;
                if (NavMesh.SamplePosition(rnd, out var hit, 4f, NavMesh.AllAreas))
                {
                    result = hit.position;
                    return true;
                }
            }
            result = center;
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.8f);
            Gizmos.DrawWireCube(transform.position, Size);
        }
    }
}
