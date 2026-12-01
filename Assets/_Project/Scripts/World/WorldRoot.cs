using System.Collections.Generic;
using PMW.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.World
{
    /// <summary>
    /// Marks a scene as a POLYGON MOVIE WORLD level (e.g. your San Andreas map scene).
    /// Its presence makes the PMW bootstrap start automatically when entering Play Mode.
    /// Add it via menu: PMW > World > Prepare Current Scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldRoot : MonoBehaviour
    {
        [Tooltip("Stable id stored in production files. Defaults to the scene name.")]
        public string WorldId;

        [Header("Main menu background")]
        [Tooltip("Point the menu camera circles around. Defaults to the player spawn.")]
        public Transform MenuOrbitCenter;
        public float MenuOrbitRadius = 60f;
        public float MenuOrbitHeight = 35f;
        public float MenuOrbitSpeed = 4f;

        [Header("Limits")]
        [Tooltip("Actors falling below this height are respawned at the player spawn.")]
        public float KillHeight = -200f;

        public string Id => string.IsNullOrEmpty(WorldId) ? SceneManager.GetActiveScene().name : WorldId;

        void Awake() => Services.Register(this);
        void OnDestroy() => Services.Unregister(this);

        public SpawnPoint FindPlayerSpawn()
        {
            SpawnPoint first = null;
            foreach (var sp in FindAll<SpawnPoint>())
            {
                if (sp.IsPlayerStart) return sp;
                if (first == null) first = sp;
            }
            return first;
        }

        public Pose PlayerSpawnPose
        {
            get
            {
                var sp = FindPlayerSpawn();
                if (sp != null) return new Pose(sp.transform.position, Quaternion.Euler(0f, sp.transform.eulerAngles.y, 0f));
                return new Pose(transform.position + Vector3.up, Quaternion.identity);
            }
        }

        public Vector3 MenuCenter => MenuOrbitCenter != null ? MenuOrbitCenter.position : PlayerSpawnPose.position;

        /// <summary>All active objects of a type. Uses the non-deprecated API of the running Unity version.</summary>
        public static List<T> FindAll<T>() where T : Object
        {
#if UNITY_6000_4_OR_NEWER
            return new List<T>(Object.FindObjectsByType<T>());
#elif UNITY_2023_1_OR_NEWER
            return new List<T>(Object.FindObjectsByType<T>(FindObjectsSortMode.None));
#else
            return new List<T>(Object.FindObjectsOfType<T>());
#endif
        }

        /// <summary>Any active object of a type (PMW only uses this for singletons such as WorldRoot/AppController).</summary>
        public static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
